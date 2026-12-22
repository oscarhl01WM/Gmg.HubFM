import { AppShell } from "@/shared/components/app-shell";
import { StudentProfile } from "./student-profile";

export default async function StudentProfilePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <AppShell>
    <div className="page-heading"><p className="eyebrow">Estudiantes</p><h1>Perfil del estudiante</h1></div>
    <StudentProfile key={id} id={id} />
  </AppShell>;
}
