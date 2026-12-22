"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { displayStudentValue, getStudents, type StudentPage, type StudentStatus } from "@/shared/utils/students-api";
import styles from "./students.module.css";

const states: StudentStatus[] = ["Activo", "Egresado", "Excluido", "Retiro voluntario"];

export function StudentsList() {
  const [status, setStatus] = useState<StudentStatus>("Activo");
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<StudentPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    void getStudents(status, page).then(data => {
      if (active) { setResult(data); setError(""); setLoading(false); }
    }).catch((reason: unknown) => {
      if (active) { setResult(null); setError(reason instanceof Error ? reason.message : "No fue posible consultar estudiantes."); setLoading(false); }
    });
    return () => { active = false; };
  }, [status, page, attempt]);

  function changeStatus(next: StudentStatus) {
    setLoading(true); setError(""); setResult(null); setPage(1); setStatus(next);
  }
  function changePage(next: number) {
    setLoading(true); setError(""); setResult(null); setPage(next);
  }

  return <section className={`panel ${styles.directory}`} aria-labelledby="students-title">
    <div className={styles.toolbar}>
      <div><h2 id="students-title">Lista de estudiantes</h2><p>Consulta la información de cada estudiante.</p></div>
      <div className={styles.filter}><label htmlFor="student-status">Estado</label>
        <select id="student-status" value={status} onChange={event => changeStatus(event.target.value as StudentStatus)}>
          {states.map(state => <option key={state} value={state}>{state}</option>)}
        </select>
      </div>
    </div>
    {loading && <p role="status">Cargando estudiantes…</p>}
    {error && <div role="alert" className={styles.error}><p>{error}</p><button className="action-button" type="button" onClick={() => { setLoading(true); setError(""); setAttempt(value => value + 1); }}>Reintentar</button></div>}
    {!loading && !error && result && <>
      {result.items.length === 0 ? <p className={styles.empty}>No hay estudiantes para el estado seleccionado.</p> :
        <div className="table-scroll"><table className={styles.table}>
          <thead><tr><th scope="col">Nombre</th><th scope="col">Cédula</th><th scope="col">Especialidad</th><th scope="col">Coordinación</th></tr></thead>
          <tbody>{result.items.map(student => <tr className={styles.row} key={student.id}>
            <td><Link className={styles.rowLink} href={`/shared/students/${encodeURIComponent(student.id)}`}>{displayStudentValue(student.name)}</Link></td>
            <td>{displayStudentValue(student.identification)}</td><td>{displayStudentValue(student.specialty)}</td><td>{displayStudentValue(student.coordination)}</td>
          </tr>)}</tbody>
        </table></div>}
      {result.totalPages > 1 && <div className={styles.pagination} aria-label="Paginación de estudiantes">
        <button className="action-button" type="button" disabled={page <= 1} onClick={() => changePage(page - 1)}>Anterior</button>
        <span>Página {page} de {result.totalPages}</span>
        <button className="action-button" type="button" disabled={page >= result.totalPages} onClick={() => changePage(page + 1)}>Siguiente</button>
      </div>}
    </>}
  </section>;
}
