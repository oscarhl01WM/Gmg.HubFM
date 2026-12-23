"use client";

import { useRef, useState } from "react";
import {
  LocalPreviewError,
  runLocalPreview,
  type LocalPreviewReport,
} from "@/shared/utils/local-preview-api/local-preview-api";
import styles from "./local-preview-panel.module.css";

export function LocalPreviewPanel() {
  const [report, setReport] = useState<LocalPreviewReport | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const inProgress = useRef(false);

  async function handlePreview() {
    if (inProgress.current) return;
    inProgress.current = true;
    setLoading(true);
    setError(null);
    setReport(null);
    try {
      setReport(await runLocalPreview());
    } catch (cause) {
      setError(
        cause instanceof LocalPreviewError
          ? cause.message
          : "No fue posible completar la lectura local.",
      );
    } finally {
      inProgress.current = false;
      setLoading(false);
    }
  }

  const counts: [string, number | null][] = report
    ? [
        ["Negocios encontrados", report.total],
        ["Activos", report.active],
        ["Históricos", report.historical],
        ["Estado desconocido o vacío", report.unknownState],
        ["Sin contacto", report.noContact],
        ["Con un contacto", report.oneContact],
        ["Con varios contactos", report.multipleContacts],
        ["Negocios activos en conflicto", report.activeConflicts],
      ]
    : [];

  return (
    <section
      className={`panel ${styles.panel}`}
      aria-labelledby="preview-title"
    >
      <span className={styles.badge}>Solo desarrollo · Solo lectura</span>
      <h2 id="preview-title">Consultar negocios de HubSpot</h2>
      <p>
        Revisa los negocios no archivados del pipeline configurado sin crear ni
        actualizar estudiantes.
      </p>
      <button
        className={styles.button}
        type="button"
        onClick={handlePreview}
        disabled={loading}
      >
        {loading ? "Consultando…" : "Ejecutar lectura"}
      </button>
      {loading && (
        <p role="status">
          Consultando HubSpot. Esto puede tardar unos momentos.
        </p>
      )}
      {error && (
        <p className={styles.error} role="alert">
          {error}
        </p>
      )}
      {report && (
        <div className={styles.results} aria-live="polite">
          <h3>
            {report.isComplete ? "Lectura completada" : "Lectura incompleta"}
          </h3>
          {!report.isComplete && (
            <p className={styles.error}>
              No fue posible consultar toda la información. Los conteos son
              parciales; vuelve a intentarlo.
            </p>
          )}
          <p>Pipeline: {report.pipelineId}</p>
          <dl className={styles.counts}>
            {counts.map(([label, value]) => (
              <div key={label}>
                <dt>{label}</dt>
                <dd>{value ?? "No disponible"}</dd>
              </div>
            ))}
          </dl>
          <p>
            La revisión no incluye negocios archivados ni activos de otros
            pipelines. No se modificaron estudiantes ni registros de HubSpot.
          </p>
        </div>
      )}
    </section>
  );
}
