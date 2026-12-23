import { AppShell } from "@/shared/components/app-shell/app-shell";
import { LoginForm } from "./login-form";

export default function LoginPage() {
  return <AppShell><div className="page-heading"><p className="eyebrow">Hub Fundación Monge</p><h1>Iniciar sesión</h1></div><section className="panel form-panel"><LoginForm /></section></AppShell>;
}
