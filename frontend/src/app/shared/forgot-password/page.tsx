import Link from "next/link";
import { AppShell } from "@/shared/components/app-shell/app-shell";

export default function ForgotPasswordPage() {
  return <AppShell><div className="page-heading"><p className="eyebrow">Acceso</p><h1>Recuperar contraseña</h1></div>
    <section className="panel form-panel" aria-labelledby="recovery-info">
      <h2 id="recovery-info">Función en preparación</h2>
      <p>La recuperación por correo todavía no está disponible. Solicita ayuda a un administrador del Hub.</p>
      <div className="hub-form placeholder-form" aria-label="Vista previa de recuperación">
        <label htmlFor="preview-email">Correo electrónico</label>
        <input id="preview-email" type="email" placeholder="persona@ejemplo.com" disabled />
        <button type="button" disabled>Enviar enlace</button>
        <Link href="/shared/login">Volver a iniciar sesión</Link>
      </div>
    </section></AppShell>;
}
