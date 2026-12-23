"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import {
  displayStudentValue,
  getStudents,
  type StudentFilters,
  type StudentPage,
  type StudentStatus,
} from "@/shared/utils/students-api/students-api";
import styles from "./students.module.css";

const states: StudentStatus[] = ["Activo", "Egresado", "Excluido", "Retiro voluntario"];
const filterDelayMs = 300;
const textColumns = [
  { key: "name", title: "Nombre y apellido", label: "Filtrar por nombre y apellido" },
  { key: "identification", title: "Cédula", label: "Filtrar por cédula" },
  { key: "specialty", title: "Especialidad", label: "Filtrar por especialidad" },
] as const;

function emptyFilters(): StudentFilters {
  return Object.fromEntries(textColumns.map(column => [column.key, ""]));
}

function filtersEqual(left: StudentFilters, right: StudentFilters): boolean {
  return textColumns.every(column => (left[column.key] ?? "") === (right[column.key] ?? ""));
}

export function StudentsList() {
  const [status, setStatus] = useState<StudentStatus>("Activo");
  const [page, setPage] = useState(1);
  const [filterText, setFilterText] = useState<StudentFilters>(emptyFilters);
  const [filters, setFilters] = useState<StudentFilters>(emptyFilters);
  const [coordination, setCoordination] = useState<string | undefined>();
  const [canClearCoordination, setCanClearCoordination] = useState<boolean | null>(null);
  const initialCoordinationResolved = useRef(false);
  const [result, setResult] = useState<StudentPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (filtersEqual(filterText, filters)) return;
    const timeout = window.setTimeout(() => setFilters(filterText), filterDelayMs);
    return () => window.clearTimeout(timeout);
  }, [filterText, filters]);

  useEffect(() => {
    let active = true;
    void getStudents(status, page, filters, coordination).then(data => {
      if (active) {
        if (!initialCoordinationResolved.current) {
          initialCoordinationResolved.current = true;
          setCanClearCoordination(data.selectedCoordination === null);
        }
        setResult(data);
        setError("");
        setLoading(false);
      }
    }).catch((reason: unknown) => {
      if (active) {
        setResult(null);
        setError(reason instanceof Error ? reason.message : "No fue posible consultar estudiantes.");
        setLoading(false);
      }
    });
    return () => { active = false; };
  }, [status, page, filters, coordination, attempt]);

  function changeStatus(next: StudentStatus) {
    setLoading(true); setError(""); setResult(null); setPage(1); setStatus(next);
  }

  function changeFilter(column: string, value: string) {
    setLoading(true); setError(""); setPage(1);
    setFilterText(current => ({ ...current, [column]: value }));
  }

  function changeCoordination(next: string) {
    setLoading(true); setError(""); setResult(null); setPage(1); setCoordination(next);
  }

  function changePage(next: number) {
    setLoading(true); setError(""); setResult(null); setPage(next);
  }

  function clearFilters() {
    const cleared = emptyFilters();
    setLoading(true); setError(""); setResult(null);
    setFilterText(cleared); setFilters(cleared);
    setStatus("Activo"); setCoordination(undefined); setPage(1);
  }

  const selectedCoordination = coordination ?? result?.selectedCoordination ?? "";
  const filtersPending = !filtersEqual(filterText, filters);

  return <section className={`panel ${styles.directory}`} aria-labelledby="students-title">
    <div className={styles.toolbar}>
      <div>
        <h2 id="students-title">Lista de estudiantes</h2>
        <p>Consulta la información de cada estudiante.</p>
      </div>
      <div className={styles.toolbarControls}>
        <div className={styles.filter}>
          <label htmlFor="student-status">Estado</label>
          <select id="student-status" value={status} onChange={event => changeStatus(event.target.value as StudentStatus)}>
            {states.map(state => <option key={state} value={state}>{state}</option>)}
          </select>
        </div>
        <button className="action-button" type="button" onClick={clearFilters}>Limpiar filtros</button>
      </div>
    </div>
    {(loading || filtersPending) && <p role="status">Cargando estudiantes…</p>}
    {error && <div role="alert" className={styles.error}><p>{error}</p><button className="action-button" type="button" onClick={() => { setLoading(true); setError(""); setAttempt(value => value + 1); }}>Reintentar</button></div>}
    {!error && result && <>
      <div className="table-scroll" aria-busy={loading || filtersPending}><table className={styles.table}>
        <thead><tr>
          {textColumns.map(column => <th scope="col" key={column.key}>
            <span>{column.title}</span>
            <label className={styles.visuallyHidden} htmlFor={`student-filter-${column.key}`}>{column.label}</label>
            <input id={`student-filter-${column.key}`} className={styles.columnFilter} type="search"
              value={filterText[column.key] ?? ""} placeholder="Filtrar"
              onChange={event => changeFilter(column.key, event.target.value)} />
          </th>)}
          <th scope="col">
            <span>Coordinación</span>
            <label className={styles.visuallyHidden} htmlFor="student-coordination">Filtrar por coordinación</label>
            <select id="student-coordination" className={styles.coordinationFilter}
              value={selectedCoordination} onChange={event => changeCoordination(event.target.value)}>
              {canClearCoordination && <option value="">Todas las coordinaciones</option>}
              {result.coordinationOptions.map(option => <option key={option} value={option}>{option}</option>)}
            </select>
          </th>
        </tr></thead>
        <tbody>{result.items.length === 0
          ? <tr><td className={styles.empty} colSpan={textColumns.length + 1}>No hay estudiantes para los filtros seleccionados.</td></tr>
          : result.items.map(student => <tr className={styles.row} key={student.id}>
            {textColumns.map(column => <td key={column.key}>
              {column.key === "name"
                ? <Link className={styles.rowLink} href={`/shared/students/${encodeURIComponent(student.id)}`}>{displayStudentValue(student.name)}</Link>
                : displayStudentValue(student[column.key])}
            </td>)}
            <td>{displayStudentValue(student.coordination)}</td>
          </tr>)}</tbody>
      </table></div>
      {result.totalPages > 1 && <div className={styles.pagination} aria-label="Paginación de estudiantes">
        <button className="action-button" type="button" disabled={page <= 1} onClick={() => changePage(page - 1)}>Anterior</button>
        <span>Página {page} de {result.totalPages}</span>
        <button className="action-button" type="button" disabled={page >= result.totalPages} onClick={() => changePage(page + 1)}>Siguiente</button>
      </div>}
    </>}
  </section>;
}
