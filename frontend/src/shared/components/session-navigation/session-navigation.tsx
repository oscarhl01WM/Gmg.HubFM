"use client";

import Link from "next/link";
import { useEffect, useId, useRef, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { apiRequest } from "@/shared/utils/api-client/api-client";

type Session = { email: string; role: string; mustChangePassword: boolean };

export function SessionNavigation() {
  const [session, setSession] = useState<Session | null>(null);
  const [menuOpen, setMenuOpen] = useState(false);
  const [adminOverride, setAdminOverride] = useState<{ pathname: string; open: boolean } | null>(null);
  const [error, setError] = useState("");
  const accountButton = useRef<HTMLButtonElement>(null);
  const menuId = useId();
  const adminMenuId = useId();
  const pathname = usePathname();
  const router = useRouter();

  useEffect(() => {
    let active = true;
    void apiRequest("/api/v1/auth/session").then(async response => {
      const current: Session | null = response.ok ? await response.json() : null;
      if (active) setSession(current);
    }).catch(() => { if (active) setSession(null); });
    return () => { active = false; };
  }, [pathname]);

  async function signOut() {
    try {
      const response = await apiRequest("/api/v1/auth/session", { method: "DELETE" });
      if (response.ok) {
        setMenuOpen(false);
        setSession(null);
        router.push("/shared/login");
        router.refresh();
        return;
      }
    } catch {
      // La sesión permanece visible si el servidor no confirma el cierre.
    }
    setError("No fue posible cerrar sesión.");
  }

  function closeOnEscape(event: React.KeyboardEvent<HTMLDivElement>) {
    if (event.key === "Escape" && menuOpen) {
      setMenuOpen(false);
      accountButton.current?.focus();
    }
  }

  const usersActive = pathname === "/admin/users" || pathname.startsWith("/admin/users/");
  const studentsActive = pathname === "/shared/students" || pathname.startsWith("/shared/students/");
  const activityTypesActive = pathname === "/admin/activity-types" || pathname.startsWith("/admin/activity-types/");
  const synchronizationActive = pathname === "/admin/synchronization" || pathname.startsWith("/admin/synchronization/");
  const adminOpen = adminOverride?.pathname === pathname ? adminOverride.open : activityTypesActive || synchronizationActive;
  const coverageActive = pathname === "/coverage" || pathname.startsWith("/coverage/");
  return <>
    <div className="nav-primary">
      <Link className="nav-link" href="/" aria-current={pathname === "/" ? "page" : undefined}>Inicio</Link>
      {session && !session.mustChangePassword && (session.role === "SuperAdmin" || session.role === "Coordination") &&
        <Link className="nav-link" href="/shared/students" aria-current={studentsActive ? "page" : undefined}>Estudiantes</Link>}
      {session && !session.mustChangePassword && session.role === "Coordination" &&
        <Link className="nav-link" href="/coverage" aria-current={coverageActive ? "page" : undefined}>Cobertura temporal</Link>}
      {session && !session.mustChangePassword && session.role === "SuperAdmin" &&
        <Link className="nav-link" href="/admin/users" aria-current={usersActive ? "page" : undefined}>Usuarios y coberturas</Link>}
      {session && !session.mustChangePassword && session.role === "SuperAdmin" &&
        <div className="nav-section">
          <button className="nav-link nav-toggle" type="button" aria-expanded={adminOpen} aria-controls={adminMenuId}
            onClick={() => setAdminOverride({ pathname, open: !adminOpen })}>
            Administración <span aria-hidden="true">{adminOpen ? "−" : "+"}</span>
          </button>
          <div className="nav-submenu" id={adminMenuId} hidden={!adminOpen}>
            <Link className="nav-link" href="/admin/activity-types"
              aria-current={activityTypesActive ? "page" : undefined}>Tipos de actividad</Link>
            <Link className="nav-link" href="/admin/synchronization"
              aria-current={synchronizationActive ? "page" : undefined}>Sincronización de datos</Link>
          </div>
        </div>}
      {!session && <Link className="nav-link" href="/shared/login" aria-current={pathname === "/shared/login" ? "page" : undefined}>Iniciar sesión</Link>}
    </div>
    {session && <div className="account-section" onKeyDown={closeOnEscape}>
      <div id={menuId} className="account-options" hidden={!menuOpen}>
        <Link className="nav-link" href="/shared/change-password" aria-current={pathname === "/shared/change-password" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Cambiar contraseña</Link>
        <button className="nav-link nav-button" type="button" onClick={() => void signOut()}>Cerrar sesión</button>
        {error && <p className="account-error" role="alert">{error}</p>}
      </div>
      <button ref={accountButton} className="account-trigger" type="button" aria-expanded={menuOpen} aria-controls={menuId} onClick={() => setMenuOpen(value => !value)}>
        <span className="account-avatar" aria-hidden="true">{session.email?.charAt(0).toUpperCase() || "U"}</span>
        <span className="account-identity">
          <span className="account-name" title={session.email}>{session.email || "Mi cuenta"}</span>
          <span className="account-role">{session.role === "SuperAdmin" ? "Super admin" : "Coordinación"}</span>
        </span>
        <span className="account-chevron" aria-hidden="true">{menuOpen ? "⌄" : "⌃"}</span>
      </button>
    </div>}
  </>;
}
