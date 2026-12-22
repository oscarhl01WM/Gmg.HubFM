"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { displayStudentValue, getStudent, type Student } from "@/shared/utils/students-api";
import styles from "./student-profile.module.css";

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

  return <section className={`panel ${styles.profile}`} aria-labelledby="profile-title">
    <Link className={styles.back} href="/shared/students">← Volver a estudiantes</Link>
    <h2 id="profile-title">Información del estudiante</h2>
    {!student && !error && <p role="status">Cargando perfil…</p>}
    {error && <div role="alert"><p>{error}</p><button className="action-button" type="button" onClick={() => { setError(""); setAttempt(value => value + 1); }}>Reintentar</button></div>}
    {student && <dl className={styles.details}>
      <div><dt>Nombre</dt><dd>{displayStudentValue(student.name)}</dd></div>
      <div><dt>Cédula</dt><dd>{displayStudentValue(student.identification)}</dd></div>
      <div><dt>Especialidad</dt><dd>{displayStudentValue(student.specialty)}</dd></div>
      <div><dt>Coordinación</dt><dd>{displayStudentValue(student.coordination)}</dd></div>
    </dl>}
  </section>;
}
