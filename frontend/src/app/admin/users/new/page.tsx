import { AppShell } from "@/shared/components/app-shell/app-shell";
import { AdminOnly } from "../admin-only";
import { UserCreateForm } from "../user-create-form";

export default function Page() {
  return <AppShell>
    <div className="page-heading"><p className="eyebrow">Administración · Usuarios</p><h1>Crear usuario</h1></div>
    <AdminOnly><UserCreateForm /></AdminOnly>
  </AppShell>;
}
