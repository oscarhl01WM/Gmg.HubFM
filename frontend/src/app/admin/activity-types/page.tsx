import { AppShell } from "@/shared/components/app-shell/app-shell";
import { ActivityTypesPage } from "./activity-types-page";

export default function Page() {
  return <AppShell><div className="page-heading"><p className="eyebrow">Administración</p><h1>Tipos de actividad</h1></div><ActivityTypesPage /></AppShell>;
}
