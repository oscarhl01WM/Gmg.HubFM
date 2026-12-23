"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { useClientReady } from "@/shared/components/use-client-ready/use-client-ready";

export function LoginForm() {
  const router = useRouter();
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);
  const ready = useClientReady();

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setBusy(true);
    const form = new FormData(event.currentTarget);
    try {
      const response = await apiRequest("/api/v1/auth/session", {
        method: "POST",
        body: JSON.stringify({ email: form.get("email"), password: form.get("password") }),
      });
      if (!response.ok) {
        setMessage("No fue posible iniciar sesión. Revisa tus datos o intenta más tarde.");
        return;
      }
      const session: { role: string; mustChangePassword: boolean } = await response.json();
      router.push(session.mustChangePassword ? "/shared/change-password" : session.role === "SuperAdmin" ? "/admin/users" : "/");
      router.refresh();
    } catch {
      setMessage("No fue posible conectar con el servicio. Intenta más tarde.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="hub-form" method="post" action="/shared/login" onSubmit={submit}>
      <label htmlFor="login-email">Correo electrónico</label>
      <input id="login-email" name="email" type="email" autoComplete="username" required />
      <label htmlFor="login-password">Contraseña</label>
      <input id="login-password" name="password" type="password" autoComplete="current-password" required />
      {!ready && <p role="status">Preparando el formulario. Si no se activa, actualiza la página y comprueba que JavaScript esté habilitado.</p>}
      {message && <p className="form-error" role="alert">{message}</p>}
      <button type="submit" disabled={!ready || busy}>{busy ? "Ingresando…" : "Ingresar"}</button>
      <Link href="/shared/forgot-password">¿Olvidaste tu contraseña?</Link>
    </form>
  );
}
