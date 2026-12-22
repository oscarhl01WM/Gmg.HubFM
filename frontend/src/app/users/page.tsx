import { AppShell } from "@/shared/ui/app-shell";
import { UsersPage } from "./users-page";

export default function Page() {
  return <AppShell><div className="page-heading"><p className="eyebrow">Administración</p><h1>Usuarios</h1></div><UsersPage /></AppShell>;
}
