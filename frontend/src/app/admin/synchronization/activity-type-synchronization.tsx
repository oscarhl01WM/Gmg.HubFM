"use client";

import { useState } from "react";
import type { ActivityTypeSynchronizationResult } from "./activity-type-synchronization-client";
import styles from "./activity-type-synchronization.module.css";

type Props = { client: { start: () => Promise<ActivityTypeSynchronizationResult> } };

const statusLabels = {
  completed: "Completada",
  partial: "Completada con errores",
  failed: "Fallida",
  empty: "Sin propiedades",
} as const;

export function ActivityTypeSynchronization({ client }: Props) {
  const [pending, setPending] = useState(false);
  const [result, setResult] = useState<ActivityTypeSynchronizationResult | null>(null);
  const [error, setError] = useState("");

  async function start() {
    if (pending) return;
    setPending(true);
    setResult(null);
    setError("");
    try { setResult(await client.start()); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "No fue posible iniciar la sincronización."); }
    finally { setPending(false); }
  }

  return <section className={styles.panel} aria-labelledby="activity-type-sync-title">
    <h2 id="activity-type-sync-title">Sincronizar tipos de actividad</h2>
    <p>Actualiza los nombres y las opciones de las propiedades vinculadas a HubSpot.</p>
    <button className={styles.button} type="button" disabled={pending} onClick={() => void start()}>
      {pending ? "Sincronizando…" : "Sincronizar tipos"}
    </button>
    {pending && <p role="status">Sincronizando tipos de actividad…</p>}
    {error && <p role="alert" className={styles.error}>{error}</p>}
    {result && <div aria-live="polite" className={styles.result}>
      <h3>{statusLabels[result.status]}</h3>
      {result.status === "empty" ? <p>No hay propiedades vinculadas para sincronizar.</p> : <>
        <dl className={styles.counts}>
          <div><dt>Actualizadas</dt><dd>{result.updated}</dd></div>
          <div><dt>Sin cambios</dt><dd>{result.unchanged}</dd></div>
          <div><dt>Con error</dt><dd>{result.failed}</dd></div>
        </dl>
        {result.errors.length > 0 && <><h4>Propiedades con error</h4><ul>{result.errors.map((entry, index) =>
          <li key={`${entry.internalName}-${index}`}>{entry.internalName}: {entry.message}</li>)}</ul></>}
      </>}
    </div>}
  </section>;
}
