import { AppShell } from "@/shared/components/app-shell/app-shell";
import { ChangePasswordForm } from "./password-form";

export default function ChangePasswordPage() {
  return <AppShell><div className="page-heading"><p className="eyebrow">Acceso</p><h1>Cambiar contraseña</h1></div><section className="panel form-panel"><ChangePasswordForm /></section></AppShell>;
}
