"use client";

import { useCallback, useEffect, useState } from "react";
import { apiRequest } from "@/shared/utils/api-client";
import { CoveragesPanel } from "./coverages-panel";

type User = { id: string; email: string; role: string; status: string; mustChangePassword: boolean; canEditAcrossPortfolios: boolean };

export function UsersPage() {
  const [users, setUsers] = useState<User[]>([]);
  const [authorized, setAuthorized] = useState(false);
  const [showCoverages, setShowCoverages] = useState(false);
  const [message, setMessage] = useState("");
  const [reactivating, setReactivating] = useState<User | null>(null);
  const [changingCrossPortfolio, setChangingCrossPortfolio] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      const response = await apiRequest("/api/v1/admin/users");
      if (!response.ok) { setAuthorized(false); setMessage("Inicia sesión con una cuenta Super admin para administrar usuarios."); return; }
      setUsers(await response.json());
      setAuthorized(true);
    } catch { setAuthorized(false); setMessage("No fue posible conectar con el servicio."); }
  }, []);
  useEffect(() => {
    let cancelled = false;
    void apiRequest("/api/v1/admin/users").then(async response => {
      if (cancelled) return;
      if (!response.ok) { setAuthorized(false); setMessage("Inicia sesión con una cuenta Super admin para administrar usuarios."); return; }
      const result: User[] = await response.json();
      if (!cancelled) { setUsers(result); setAuthorized(true); }
    }).catch(() => { if (!cancelled) { setAuthorized(false); setMessage("No fue posible conectar con el servicio."); } });
    return () => { cancelled = true; };
  }, []);

  async function create(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const target = event.currentTarget;
    const form = new FormData(target);
    try {
      const response = await apiRequest("/api/v1/admin/users", { method: "POST", body: JSON.stringify({ email: form.get("email"), role: form.get("role"), temporaryPassword: form.get("password") }) });
      if (!response.ok) { setMessage("No se pudo crear la cuenta. Verifica el correo, perfil y contraseña temporal."); return; }
      target.reset();
      setMessage("Cuenta creada. Entrega la contraseña temporal por un medio seguro.");
      await load();
    } catch { setMessage("No fue posible conectar con el servicio."); }
  }

  async function changeRole(user: User, role: string) {
    try {
      const response = await apiRequest(`/api/v1/admin/users/${user.id}/role`, { method: "PATCH", body: JSON.stringify({ role }) });
      if (!response.ok) { setMessage("No se pudo cambiar el perfil. Debe permanecer al menos un Super admin activo."); await load(); return; }
      setMessage("Perfil actualizado.");
      await load();
    } catch { setMessage("No fue posible conectar con el servicio."); }
  }

  async function changeCrossPortfolio(user: User) {
    const enabled = !user.canEditAcrossPortfolios;
    const operation = enabled ? "conceder" : "retirar";
    if (!window.confirm(`¿Confirmas ${operation} el permiso de edición transversal para ${user.email}?`)) return;
    setChangingCrossPortfolio(user.id);
    try {
      const response = await apiRequest(`/api/v1/admin/users/${user.id}/cross-portfolio-edit`, {
        method: "PATCH", body: JSON.stringify({ enabled }),
      });
      if (!response.ok) { setMessage("No se pudo cambiar el permiso de edición transversal."); await load(); return; }
      setMessage(enabled ? "Permiso transversal concedido." : "Permiso transversal retirado.");
      await load();
    } catch { setMessage("No fue posible conectar con el servicio."); }
    finally { setChangingCrossPortfolio(null); }
  }

  async function deactivate(user: User) {
    if (!window.confirm(`¿Desactivar la cuenta ${user.email}?`)) return;
    try {
      const response = await apiRequest(`/api/v1/admin/users/${user.id}/deactivation`, { method: "POST" });
      if (!response.ok) { setMessage("No se pudo desactivar la cuenta. Debe permanecer al menos un Super admin activo."); return; }
      setMessage("Cuenta desactivada.");
      await load();
    } catch { setMessage("No fue posible conectar con el servicio."); }
  }

  async function reactivate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!reactivating) return;
    const form = new FormData(event.currentTarget);
    try {
      const response = await apiRequest(`/api/v1/admin/users/${reactivating.id}/reactivation`, { method: "POST", body: JSON.stringify({ temporaryPassword: form.get("temporaryPassword") }) });
      if (!response.ok) { setMessage("No se pudo reactivar. Verifica la contraseña y que otra cuenta activa no use ese correo."); return; }
      setReactivating(null);
      setMessage("Cuenta reactivada. Entrega la contraseña temporal por un medio seguro.");
      await load();
    } catch { setMessage("No fue posible conectar con el servicio."); }
  }

  return <>
    {message && <p className="status-message" role="status">{message}</p>}
    {authorized && <>
      <button type="button" aria-expanded={showCoverages} onClick={() => setShowCoverages(value => !value)}>{showCoverages ? "Cerrar coberturas" : "Administrar coberturas"}</button>
      {showCoverages && <CoveragesPanel />}
      <section className="panel form-panel" aria-labelledby="new-user-heading">
        <h2 id="new-user-heading">Crear usuario</h2>
        <form className="hub-form" method="post" action="/users" onSubmit={create}>
          <label htmlFor="user-email">Correo electrónico</label><input id="user-email" name="email" type="email" required />
          <label htmlFor="user-role">Perfil</label><select id="user-role" name="role"><option value="Coordination">Coordinación</option><option value="SuperAdmin">Super admin</option></select>
          <label htmlFor="temporary-password">Contraseña temporal</label><input id="temporary-password" name="password" type="password" autoComplete="new-password" minLength={8} maxLength={256} required />
          <p>Debe tener entre 8 y 128 caracteres e incluir mayúsculas, minúsculas y números. La persona deberá cambiarla al ingresar.</p>
          <button type="submit">Crear usuario</button>
        </form>
      </section>
      <section className="panel users-list" aria-labelledby="users-heading"><h2 id="users-heading">Cuentas</h2>
        <div className="table-scroll"><table><thead><tr><th>Correo</th><th>Perfil</th><th>Estado</th><th>Edición transversal</th><th>Acciones</th></tr></thead><tbody>
          {users.map(user => {
            const eligibleForCrossPortfolio = user.role === "Coordination" && user.status === "Active";
            return <tr key={user.id}><td>{user.email}</td><td><select aria-label={`Perfil de ${user.email}`} value={user.role} onChange={event => void changeRole(user, event.target.value)}><option value="Coordination">Coordinación</option><option value="SuperAdmin">Super admin</option></select></td><td>{user.status === "Deactivated" ? "Desactivada" : user.mustChangePassword ? "Cambio de contraseña pendiente" : "Activa"}</td><td>
              {eligibleForCrossPortfolio ? <button className="action-button" type="button" aria-pressed={user.canEditAcrossPortfolios}
                aria-label={`${user.canEditAcrossPortfolios ? "Retirar" : "Conceder"} edición transversal a ${user.email}`}
                disabled={changingCrossPortfolio === user.id} onClick={() => void changeCrossPortfolio(user)}>
                {user.canEditAcrossPortfolios ? "Concedido" : "No concedido"}
              </button> : "No aplica"}
            </td><td>{user.status === "Deactivated" ? <button className="action-button" type="button" onClick={() => setReactivating(user)}>Reactivar</button> : <button className="action-button" type="button" onClick={() => void deactivate(user)}>Desactivar</button>}</td></tr>;
          })}
        </tbody></table></div>
        {reactivating && <form className="hub-form reactivation-form" method="post" action="/users" onSubmit={reactivate}>
          <h3>Reactivar {reactivating.email}</h3>
          <label htmlFor="reactivation-password">Contraseña temporal</label><input id="reactivation-password" name="temporaryPassword" type="password" autoComplete="new-password" minLength={8} maxLength={256} required />
          <p>Debe tener entre 8 y 128 caracteres e incluir mayúsculas, minúsculas y números. La persona deberá cambiarla al ingresar.</p>
          <button type="submit">Confirmar reactivación</button><button type="button" onClick={() => setReactivating(null)}>Cancelar</button>
        </form>}
      </section>
    </>}
  </>;
}
