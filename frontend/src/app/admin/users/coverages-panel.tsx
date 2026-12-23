"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { createCoverageClient, CoverageApiError, type Coverage, type CoveragePerson, type CoverageStatus } from "@/shared/coverage/coverage-client";
import { CoverageHistoryPanel } from "@/shared/coverage/coverage-history";
import styles from "./coverages-panel.module.css";

const labels: Record<CoverageStatus, string> = { Scheduled: "Programada", Active: "Vigente", Expired: "Vencida", Revoked: "Revocada" };

export function CoveragesPanel() {
  const client = useMemo(() => createCoverageClient(), []);
  const [items, setItems] = useState<Coverage[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState<Coverage | null>(null);
  const [editStart, setEditStart] = useState("");
  const [editEnd, setEditEnd] = useState("");
  const [conflicted, setConflicted] = useState(false);
  const [historyId, setHistoryId] = useState<string | null>(null);

  const load = useCallback(async () => {
    const data = await client.list("all", page, 50);
    setItems(data.items);
    setTotal(data.totalCount);
  }, [client, page]);

  useEffect(() => {
    let active = true;
    void client.list("all", page, 50).then(result => {
      if (active) { setItems(result.items); setTotal(result.totalCount); }
    }).catch(() => { if (active) setMessage("No fue posible cargar las coberturas."); });
    return () => { active = false; };
  }, [client, page]);

  async function changeDates(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!editing?.version || !editStart || !editEnd || editStart > editEnd) { setMessage("Indica un rango de fechas válido."); return; }
    try {
      await client.changeDates(editing.id, { startDate: editStart, endDate: editEnd, version: editing.version });
      setEditing(null);
      setMessage("Fechas actualizadas.");
      await load().catch(() => setMessage("Fechas actualizadas, pero no fue posible actualizar la lista."));
    } catch (error) {
      if (error instanceof CoverageApiError && error.status === 409) { setConflicted(true); setMessage("La cobertura cambió. Recarga y revisa la versión actual antes de guardar."); }
      else setMessage(error instanceof Error ? error.message : "No se pudieron cambiar las fechas.");
    }
  }

  async function reloadEditing() {
    if (!editing) return;
    try {
      const current = await client.get(editing.id);
      setEditing(current);
      setConflicted(false);
      setMessage(`Versión actual: ${current.startDate} a ${current.endDate}. Revisa las fechas que deseas guardar.`);
      await load().catch(() => setMessage("La cobertura se recargó, pero no fue posible actualizar la lista. Revisa las fechas consultadas antes de guardar."));
    } catch { setMessage("No fue posible recargar la cobertura."); }
  }

  async function revoke(item: Coverage) {
    if (!item.version || !window.confirm("¿Confirmas revocar esta cobertura?")) return;
    try {
      await client.revoke(item.id, item.version);
      setMessage("Cobertura revocada.");
      await load().catch(() => setMessage("Cobertura revocada, pero no fue posible actualizar la lista."));
    } catch (error) {
      setMessage(error instanceof CoverageApiError && error.status === 409 ? "La cobertura cambió. Recarga y revisa antes de continuar." : error instanceof Error ? error.message : "No se pudo revocar la cobertura.");
      if (error instanceof CoverageApiError && error.status === 409) await load().catch(() => undefined);
    }
  }

  return <section className={`panel ${styles.panel}`} aria-labelledby="coverage-list-heading">
    {message && <p className="status-message" role="status">{message}</p>}
    {items.length === 0 ? <p>No hay coberturas registradas.</p> : <div className="table-scroll"><table>
      <thead><tr><th>Coordinación cubierta</th><th>Delegada</th><th>Otorgada por</th><th>Inicio</th><th>Fin</th><th>Estado</th><th>Acciones</th></tr></thead>
      <tbody>{items.map(item => <tr key={item.id}><td>{item.covered.label}</td><td>{item.delegate.label}</td><td>{item.createdBy.label}</td><td>{item.startDate}</td><td>{item.endDate}</td><td>{labels[item.temporalStatus]}{item.suspended ? " · Suspendida" : ""}</td><td>
        <button type="button" onClick={() => setHistoryId(item.id)}>Ver historial</button>
        {item.temporalStatus !== "Revoked" && <><button type="button" onClick={() => { setEditing(item); setEditStart(item.startDate); setEditEnd(item.endDate); setConflicted(false); }}>Editar fechas</button>
          <button type="button" onClick={() => void revoke(item)}>Revocar</button></>}
      </td></tr>)}</tbody></table></div>}
    <div aria-label="Paginación global"><button type="button" disabled={page === 1} onClick={() => setPage(value => value - 1)}>Anterior</button><span> Página {page} </span><button type="button" disabled={page * 50 >= total} onClick={() => setPage(value => value + 1)}>Siguiente</button></div>
    {editing && <form className="hub-form" onSubmit={event => void changeDates(event)}><h3>Editar cobertura de {editing.covered.label}</h3>
      <p>Fechas consultadas: {editing.startDate} a {editing.endDate}</p>
      <label htmlFor="admin-coverage-edit-start">Nuevo inicio</label><input id="admin-coverage-edit-start" type="date" value={editStart} onChange={event => setEditStart(event.target.value)} required />
      <label htmlFor="admin-coverage-edit-end">Nuevo fin</label><input id="admin-coverage-edit-end" type="date" value={editEnd} onChange={event => setEditEnd(event.target.value)} required />
      {conflicted && <button type="button" onClick={() => void reloadEditing()}>Recargar cobertura</button>}
      <button type="submit" disabled={conflicted || editing.temporalStatus === "Revoked"}>Guardar fechas</button><button type="button" onClick={() => setEditing(null)}>Cancelar</button>
    </form>}
    {historyId && <CoverageHistoryPanel key={historyId} coverageId={historyId} onClose={() => setHistoryId(null)} />}
  </section>;
}

export function CreateCoverageForm() {
  const client = useMemo(() => createCoverageClient(), []);
  const router = useRouter();
  const creatingRef = useRef(false);
  const [owners, setOwners] = useState<CoveragePerson[]>([]);
  const [delegates, setDelegates] = useState<CoveragePerson[]>([]);
  const [ownerId, setOwnerId] = useState("");
  const [delegateId, setDelegateId] = useState("");
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [creating, setCreating] = useState(false);
  const [message, setMessage] = useState("");

  useEffect(() => {
    let active = true;
    async function loadOwners() {
      const all: CoveragePerson[] = [];
      let current = 1;
      while (true) {
        const result = await client.candidates("owner", undefined, current, 50);
        all.push(...result.items);
        if (result.items.length === 0 || all.length >= result.totalCount) break;
        current++;
      }
      if (active) setOwners(all);
    }
    void loadOwners().catch(() => { if (active) setMessage("No fue posible cargar las coordinaciones."); });
    return () => { active = false; };
  }, [client]);

  useEffect(() => {
    let active = true;
    if (!ownerId) return;
    async function loadDelegates() {
      const all: CoveragePerson[] = [];
      let current = 1;
      while (true) {
        const result = await client.candidates("delegate", ownerId, current, 50);
        all.push(...result.items);
        if (result.items.length === 0 || all.length >= result.totalCount) break;
        current++;
      }
      if (active) setDelegates(all);
    }
    void loadDelegates().catch(() => { if (active) setMessage("No fue posible cargar las personas delegadas."); });
    return () => { active = false; };
  }, [client, ownerId]);

  async function create(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (creatingRef.current) return;
    if (!ownerId || !delegateId || !start || !end || start > end) { setMessage("Selecciona las coordinaciones y un rango válido."); return; }
    creatingRef.current = true;
    setCreating(true);
    setMessage("");
    try {
      await client.create({ coveredAccountId: ownerId, delegateAccountId: delegateId, startDate: start, endDate: end });
      router.push("/admin/users/coverages");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "No se pudo crear la cobertura.");
    } finally {
      creatingRef.current = false;
      setCreating(false);
    }
  }

  return <section className={`panel form-panel ${styles.panel}`} aria-labelledby="new-coverage-heading">
    <h2 id="new-coverage-heading">Datos de la cobertura</h2>
    {message && <p className="status-message" role="alert">{message}</p>}
    <form className="hub-form" onSubmit={event => void create(event)}>
      <label htmlFor="admin-coverage-owner">Coordinación cubierta</label>
      <select className="hub-select" id="admin-coverage-owner" value={ownerId} onChange={event => { setOwnerId(event.target.value); setDelegateId(""); setDelegates([]); }} required>
        <option value="">Selecciona una coordinación</option>{owners.map(person => <option key={person.id} value={person.id}>{person.label}</option>)}
      </select>
      <label htmlFor="admin-coverage-delegate">Persona delegada</label>
      <select className="hub-select" id="admin-coverage-delegate" value={delegateId} onChange={event => setDelegateId(event.target.value)} required>
        <option value="">Selecciona una coordinación</option>{delegates.map(person => <option key={person.id} value={person.id}>{person.label}</option>)}
      </select>
      <label htmlFor="admin-coverage-start">Fecha de inicio</label><input id="admin-coverage-start" type="date" value={start} onChange={event => setStart(event.target.value)} required />
      <label htmlFor="admin-coverage-end">Fecha de fin</label><input id="admin-coverage-end" type="date" value={end} onChange={event => setEnd(event.target.value)} required />
      <div className="form-actions">
        <button type="submit" disabled={creating}>{creating ? "Guardando…" : "Guardar cobertura"}</button>
        <Link className="secondary-link" href="/admin/users/coverages">Cancelar</Link>
      </div>
    </form>
  </section>;
}
