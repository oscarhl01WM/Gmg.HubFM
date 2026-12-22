"use client";

import { useEffect, useRef, useState } from "react";
import styles from "./synchronization-panel.module.css";

type Status = "pending" | "running" | "completed" | "partial" | "failed";
type Counts = {
  created: number;
  contactUpdated: number;
  unchanged: number;
  failed: number;
};
export type SynchronizationExecution = {
  executionId: string;
  status: Status;
  counts?: Counts;
};

export type SynchronizationClient = {
  start(): Promise<SynchronizationExecution>;
  get(executionId: string): Promise<SynchronizationExecution>;
  latest?(): Promise<SynchronizationExecution | null>;
};

export class SynchronizationError extends Error {}

type Props = { canManage: boolean; client: SynchronizationClient };

const statusLabels: Record<Status, string> = {
  pending: "Pendiente",
  running: "En curso",
  completed: "Completada",
  partial: "Parcial",
  failed: "Fallida",
};

// La visibilidad es informativa; la autorización efectiva corresponde al servidor.
export function SynchronizationPanel({ canManage, client }: Props) {
  const [execution, setExecution] = useState<SynchronizationExecution | null>(
    null,
  );
  const [busyAction, setBusyAction] = useState<"start" | "refresh" | null>(
    null,
  );
  const [error, setError] = useState<string | null>(null);
  const inFlight = useRef(false);
  const startedLocally = useRef(false);

  useEffect(() => {
    let mounted = true;
    if (canManage && client.latest) {
      void client.latest().then(result => { if (mounted && !startedLocally.current && result) setExecution(result); }).catch(() => {});
    }
    return () => { mounted = false; };
  }, [canManage, client]);

  if (!canManage) return null;

  const busy = busyAction !== null;
  const active =
    execution?.status === "pending" || execution?.status === "running";

  async function start() {
    if (inFlight.current || active) return;
    startedLocally.current = true;
    inFlight.current = true;
    setBusyAction("start");
    setError(null);
    try {
      setExecution(await client.start());
    } catch (cause) {
      setError(cause instanceof SynchronizationError ? cause.message : "No se pudo iniciar la sincronización. Inténtalo de nuevo.");
    } finally {
      inFlight.current = false;
      setBusyAction(null);
    }
  }

  async function refresh() {
    if (inFlight.current || !execution) return;
    inFlight.current = true;
    setBusyAction("refresh");
    setError(null);
    try {
      setExecution(await client.get(execution.executionId));
    } catch {
      setError("No se pudo consultar el estado. Inténtalo de nuevo.");
    } finally {
      inFlight.current = false;
      setBusyAction(null);
    }
  }

  return (
    <section className={styles.panel} aria-labelledby="synchronization-title">
      <h2 id="synchronization-title">Sincronización de datos</h2>
      <p>Sincroniza los negocios y contactos de estudiantes de HubSpot y consulta el resultado.</p>
      <div className={styles.actions}>
        <button
          type="button"
          className={styles.primary}
          disabled={busy || active}
          onClick={start}
        >
          Sincronizar datos
        </button>
        {execution && (
          <button
            type="button"
            className={styles.secondary}
            disabled={busy}
            onClick={refresh}
          >
            Consultar estado
          </button>
        )}
      </div>
      {busy && (
        <p role="status">
          {busyAction === "refresh"
            ? "Consultando estado…"
            : "Iniciando sincronización…"}
        </p>
      )}
      {error && (
        <p role="alert" className={styles.error}>
          {error}
        </p>
      )}
      {execution && (
        <div className={styles.result} aria-live="polite">
          <p>
            Estado: <strong>{statusLabels[execution.status]}</strong>
          </p>
          {execution.counts && (
            <dl className={styles.counts}>
              <div>
                <dt>Creados</dt>
                <dd>{execution.counts.created}</dd>
              </div>
              <div>
                <dt>Contactos actualizados</dt>
                <dd>{execution.counts.contactUpdated}</dd>
              </div>
              <div>
                <dt>Sin cambios</dt>
                <dd>{execution.counts.unchanged}</dd>
              </div>
              <div>
                <dt>Fallidos</dt>
                <dd>{execution.counts.failed}</dd>
              </div>
            </dl>
          )}
        </div>
      )}
    </section>
  );
}
