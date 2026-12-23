"use client";

import { useEffect, useMemo, useState } from "react";
import { createCoverageClient, type Coverage, type CoverageStatus } from "@/shared/coverage/coverage-client";

const statusLabels: Record<CoverageStatus, string> = {
  Scheduled: "Programada", Active: "Vigente", Expired: "Vencida", Revoked: "Revocada",
};

export function ReceivedCoverages() {
  const client = useMemo(() => createCoverageClient(), []);
  const [items, setItems] = useState<Coverage[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    void client.list("received", page, 50).then(result => {
      if (active) { setItems(result.items); setTotal(result.totalCount); setError(""); }
    }).catch(() => { if (active) setError("No fue posible cargar las coberturas recibidas."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [client, page]);

  return <section className="panel" aria-labelledby="received-coverages-heading">
    <h2 id="received-coverages-heading">Coberturas recibidas</h2>
    {error && <p className="status-message" role="alert">{error}</p>}
    {loading ? <p>Cargando coberturas…</p> : !error && (items.length === 0 ? <p>No tienes coberturas recibidas.</p> :
      <div className="table-scroll"><table><thead><tr><th>Coordinación cubierta</th><th>Otorgada por</th><th>Inicio</th><th>Fin</th><th>Estado</th></tr></thead>
        <tbody>{items.map(item => <tr key={item.id}><td>{item.covered.label}</td><td>{item.createdBy.label}</td><td>{item.startDate}</td><td>{item.endDate}</td><td>{statusLabels[item.temporalStatus]}{item.suspended ? " · Suspendida" : ""}</td></tr>)}</tbody>
      </table></div>)}
    <div aria-label="Paginación de coberturas recibidas">
      <button type="button" disabled={page === 1 || loading} onClick={() => { setLoading(true); setPage(value => value - 1); }}>Anterior</button>
      <span> Página {page} </span>
      <button type="button" disabled={page * 50 >= total || loading} onClick={() => { setLoading(true); setPage(value => value + 1); }}>Siguiente</button>
    </div>
  </section>;
}
