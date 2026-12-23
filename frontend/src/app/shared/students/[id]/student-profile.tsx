"use client";

import { useEffect, useState } from "react";
import { displayStudentValue, getStudent, type StudentProfile as Student } from "@/shared/utils/students-api/students-api";
import styles from "./student-profile.module.css";

function initials(name: string | null): string {
  const parts = name?.trim().split(/\s+/).filter(Boolean) ?? [];
  return parts.slice(0, 2).map(part => part[0]?.toLocaleUpperCase("es")).join("") || "ES";
}

export function StudentProfile({ id }: { id: string }) {
  const [student, setStudent] = useState<Student | null>(null);
  const [error, setError] = useState("");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    void getStudent(id).then(value => { if (active) { setStudent(value); setError(""); } })
      .catch((reason: unknown) => { if (active) { setStudent(null); setError(reason instanceof Error ? reason.message : "No fue posible consultar al estudiante."); } });
    return () => { active = false; };
  }, [id, attempt]);

  return <section className={`panel ${styles.profile}`} aria-label="Ficha del estudiante">
      {!student && !error && <p role="status">Cargando ficha…</p>}
      {error && <div role="alert" className={styles.error}>
        <p>{error}</p>
        <button className="action-button" type="button" onClick={() => { setError(""); setAttempt(value => value + 1); }}>Reintentar</button>
      </div>}
      {student && <>
        <header className={styles.summary}>
          <div className={styles.identity}>
            <div className={styles.avatar} aria-hidden="true">{initials(student.name)}</div>
            <h1>{displayStudentValue(student.name)}</h1>
          </div>
        </header>
        <dl className={styles.details}>
          <div><dt>Coordinación</dt><dd>{displayStudentValue(student.coordination)}</dd></div>
          <div><dt>Cédula</dt><dd>{displayStudentValue(student.identification)}</dd></div>
          <div><dt>Especialidad</dt><dd>{displayStudentValue(student.specialty)}</dd></div>
          <div><dt>Correo</dt><dd>{displayStudentValue(student.email)}</dd></div>
          <div><dt>Teléfono</dt><dd>{displayStudentValue(student.phone)}</dd></div>
        </dl>
      </>}
    </section>;
}
