"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { apiRequest } from "@/shared/utils/api-client/api-client";

type User = { id: string; email: string; role: string; status: string; mustChangePassword: boolean; canEditAcrossPortfolios: boolean };

export function UsersPage() {
  const [users, setUsers] = useState<User[]>([]);
  const [authorized, setAuthorized] = useState(false);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState("");
  const [reactivating, setReactivating] = useState<User | null>(null);
  const [changingCrossPortfolio, setChangingCrossPortfolio] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const response = await apiRequest("/api/v1/admin/users");
      if (!response.ok) {
        setAuthorized(false);
        setMessage("Inicia sesión con una cuenta Super admin para administrar usuarios.");
        return;
      }
      setUsers(await response.json());
      setAuthorized(true);
    } catch {
      setAuthorized(false);
      setMessage("No fue posible conectar con el servicio.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let active = true;
    void apiRequest("/api/v1/admin/users").then(async response => {
      if (!response.ok) {
        if (active) { setAuthorized(false); setMessage("Inicia sesión con una cuenta Super admin para administrar usuarios."); }
        return;
      }
      const result: User[] = await response.json();
      if (active) { setUsers(result); setAuthorized(true); }
    }).catch(() => {
      if (active) { setAuthorized(false); setMessage("No fue posible conectar con el servicio."); }
    }).finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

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
    {loading && <p className="status-message" role="status">Cargando usuarios…</p>}
    {message && <p className="status-message" role="status">{message}</p>}
    {authorized && <section className="panel users-list" aria-labelledby="users-heading">
      <div className="section-heading">
        <h2 id="users-heading">Usuarios</h2>
        <nav className="section-actions" aria-label="Acciones de usuarios">
          <Link className="primary-link" href="/admin/users/new">Crear usuario</Link>
          <Link className="primary-link" href="/admin/users/coverages">Administrar coberturas</Link>
        </nav>
      </div>
      <div className="table-scroll"><table><thead><tr><th>Correo</th><th>Perfil</th><th>Estado</th><th>Edición transversal</th><th>Acciones</th></tr></thead><tbody>
        {users.map(user => {
          const eligibleForCrossPortfolio = user.role === "Coordination" && user.status === "Active";
          return <tr key={user.id}><td>{user.email}</td><td><select className="hub-select" aria-label={`Perfil de ${user.email}`} value={user.role} onChange={event => void changeRole(user, event.target.value)}><option value="Coordination">Coordinación</option><option value="SuperAdmin">Super admin</option></select></td><td>{user.status === "Deactivated" ? "Desactivada" : user.mustChangePassword ? "Cambio de contraseña pendiente" : "Activa"}</td><td>
            {eligibleForCrossPortfolio ? <button className="action-button" type="button" aria-pressed={user.canEditAcrossPortfolios}
              aria-label={`${user.canEditAcrossPortfolios ? "Retirar" : "Conceder"} edición transversal a ${user.email}`}
              disabled={changingCrossPortfolio === user.id} onClick={() => void changeCrossPortfolio(user)}>
              {user.canEditAcrossPortfolios ? "Concedido" : "No concedido"}
            </button> : "No aplica"}
          </td><td>{user.status === "Deactivated" ? <button className="action-button" type="button" onClick={() => setReactivating(user)}>Reactivar</button> : <button className="action-button" type="button" onClick={() => void deactivate(user)}>Desactivar</button>}</td></tr>;
        })}
      </tbody></table></div>
      {reactivating && <form className="hub-form reactivation-form" method="post" action="/admin/users" onSubmit={reactivate}>
        <h3>Reactivar {reactivating.email}</h3>
        <label htmlFor="reactivation-password">Contraseña temporal</label><input id="reactivation-password" name="temporaryPassword" type="password" autoComplete="new-password" minLength={8} maxLength={128} required />
        <p>Debe tener entre 8 y 128 caracteres e incluir mayúsculas, minúsculas y números. La persona deberá cambiarla al ingresar.</p>
        <button type="submit">Confirmar reactivación</button><button type="button" onClick={() => setReactivating(null)}>Cancelar</button>
      </form>}
    </section>}
  </>;
}
