"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";

export function AppNavigation({ isAdmin }: Readonly<{ isAdmin: boolean }>) {
  const pathname = usePathname();
  const [expanded, setExpanded] = useState(pathname.startsWith("/admin"));

  return (
    <nav aria-label="Navegación principal">
      <Link
        className="nav-link"
        href="/shared"
        aria-current={pathname === "/shared" ? "page" : undefined}
      >
        Inicio
      </Link>
      {isAdmin && (
        <div className="nav-section">
          <button
            className="nav-link nav-toggle"
            type="button"
            aria-expanded={expanded}
            aria-controls="admin-menu"
            onClick={() => setExpanded(!expanded)}
          >
            Administración{" "}
            <span aria-hidden="true">{expanded ? "−" : "+"}</span>
          </button>
          <div className="nav-submenu" id="admin-menu" hidden={!expanded}>
            <Link
              className="nav-link"
              href="/admin/synchronization"
              aria-current={
                pathname === "/admin/synchronization" ? "page" : undefined
              }
            >
              Sincronización de datos
            </Link>
          </div>
        </div>
      )}
    </nav>
  );
}
