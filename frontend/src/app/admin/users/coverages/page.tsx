import Link from "next/link";
import { AppShell } from "@/shared/components/app-shell/app-shell";
import { AdminOnly } from "../admin-only";
import { CoveragesPanel } from "../coverages-panel";

export default function Page() {
  return <AppShell>
    <div className="page-heading"><p className="eyebrow">Administración · Usuarios</p><h1>Administrar coberturas</h1></div>
    <AdminOnly>
      <div className="section-heading">
        <h2 id="coverage-list-heading">Coberturas registradas</h2>
        <nav className="section-actions" aria-label="Acciones de coberturas">
          <Link className="primary-link" href="/admin/users/coverages/new">Crear cobertura</Link>
          <Link className="secondary-link" href="/admin/users">Volver a usuarios</Link>
        </nav>
      </div>
      <CoveragesPanel />
    </AdminOnly>
  </AppShell>;
}
