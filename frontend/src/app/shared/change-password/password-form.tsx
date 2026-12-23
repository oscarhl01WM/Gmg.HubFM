"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { useClientReady } from "@/shared/components/use-client-ready/use-client-ready";

export function ChangePasswordForm() {
  const router = useRouter();
  const [message, setMessage] = useState("");
  const ready = useClientReady();
  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    if (form.get("newPassword") !== form.get("confirm")) { setMessage("Las contraseñas nuevas no coinciden."); return; }
    try {
      const response = await apiRequest("/api/v1/auth/password-changes", { method: "POST", body: JSON.stringify({ currentPassword: form.get("currentPassword"), newPassword: form.get("newPassword") }) });
      if (!response.ok) { setMessage("Verifica la contraseña actual y los requisitos de la nueva."); return; }
      router.push("/shared/login?passwordChanged=1");
      router.refresh();
    } catch { setMessage("No fue posible conectar con el servicio."); }
  }
  return <form className="hub-form" method="post" action="/shared/change-password" onSubmit={submit}>
    <p>La contraseña debe tener entre 8 y 128 caracteres e incluir mayúsculas, minúsculas y números. Al cambiarla, se cerrarán tus sesiones.</p>
    <label htmlFor="current-password">Contraseña actual</label><input id="current-password" name="currentPassword" type="password" autoComplete="current-password" required />
    <label htmlFor="new-password">Nueva contraseña</label><input id="new-password" name="newPassword" type="password" autoComplete="new-password" minLength={8} maxLength={256} required />
    <label htmlFor="confirm-password">Confirmar contraseña nueva</label><input id="confirm-password" name="confirm" type="password" autoComplete="new-password" required />
    {!ready && <p role="status">Preparando el formulario. Si no se activa, actualiza la página y comprueba que JavaScript esté habilitado.</p>}
    {message && <p className="form-error" role="alert">{message}</p>}
    <button type="submit" disabled={!ready}>Cambiar contraseña</button>
  </form>;
}
