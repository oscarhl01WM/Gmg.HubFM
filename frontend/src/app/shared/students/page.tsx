import { AppShell } from "@/shared/components/app-shell/app-shell";
import { StudentsList } from "./students-list";

export default function StudentsPage() {
  return <AppShell>
    <div className="page-heading"><p className="eyebrow">Hub Fundación Monge</p><h1>Estudiantes</h1></div>
    <StudentsList />
  </AppShell>;
}
