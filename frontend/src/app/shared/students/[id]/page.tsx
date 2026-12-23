import { AppShell } from "@/shared/components/app-shell/app-shell";
import Link from "next/link";
import { StudentProfile } from "./student-profile";
import styles from "./student-profile.module.css";

export default async function StudentProfilePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <AppShell>
    <div className={styles.profileHeading}>
      <p className="eyebrow">Ficha de estudiante</p>
      <Link className={styles.back} href="/shared/students">← Volver a estudiantes</Link>
    </div>
    <StudentProfile key={id} id={id} />
  </AppShell>;
}
