import { AppShell } from "@/shared/components/app-shell/app-shell";
import { AdminOnly } from "../../admin-only";
import { CreateCoverageForm } from "../../coverages-panel";

export default function Page() {
  return <AppShell>
    <div className="page-heading"><p className="eyebrow">Administración · Coberturas</p><h1>Crear cobertura</h1></div>
    <AdminOnly><CreateCoverageForm /></AdminOnly>
  </AppShell>;
}
