"use client";

import { useEffect, useMemo, useState } from "react";
import { createCoverageClient, type CoverageHistory } from "./coverage-client";

const historyLabels: Record<string, string> = { Created: "Creación", DatesChanged: "Cambio de fechas", Revoked: "Revocación" };

export function CoverageHistoryPanel({ coverageId, onClose }: { coverageId: string; onClose: () => void }) {
  const client = useMemo(() => createCoverageClient(), []);
  const [history, setHistory] = useState<CoverageHistory[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    void client.history(coverageId, page, 50).then(result => {
      if (active) { setHistory(result.items); setTotal(result.totalCount); setError(""); }
    }).catch(() => { if (active) setError("No fue posible cargar el historial."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [client, coverageId, page]);

  return <section aria-labelledby="coverage-history-heading">
    <h3 id="coverage-history-heading">Historial de cobertura</h3>
    {loading ? <p>Cargando historial…</p> : error ? <p role="alert">{error}</p> :
      history.length === 0 ? <p>No hay cambios para mostrar.</p> : <ul>{history.map(item =>
        <li key={item.id}>{new Date(item.occurredAtUtc).toLocaleString("es-CR", { dateStyle: "short", timeStyle: "short" })} · {item.actor.label} · {historyLabels[item.action] ?? "Cambio"} · {item.previousStartDate ?? "—"} a {item.previousEndDate ?? "—"} → {item.newStartDate} a {item.newEndDate}</li>)}</ul>}
    <button type="button" disabled={page === 1 || loading} onClick={() => { setLoading(true); setPage(value => value - 1); }}>Historial anterior</button>
    <span> Página {page} </span>
    <button type="button" disabled={page * 50 >= total || loading} onClick={() => { setLoading(true); setPage(value => value + 1); }}>Historial siguiente</button>
    <button type="button" onClick={onClose}>Cerrar historial</button>
  </section>;
}
