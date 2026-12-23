"use client";

import { useEffect, useState, type ReactNode } from "react";
import Link from "next/link";
import { apiRequest } from "@/shared/utils/api-client/api-client";

export function AdminOnly({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<"checking" | "authorized" | "denied">("checking");
  const [message, setMessage] = useState("");

  useEffect(() => {
    let active = true;
    void apiRequest("/api/v1/admin/users").then(response => {
      if (!active) return;
      if (response.ok) setStatus("authorized");
      else {
        setMessage("Inicia sesión con una cuenta Super admin para administrar usuarios y coberturas.");
        setStatus("denied");
      }
    }).catch(() => {
      if (active) {
        setMessage("No fue posible conectar con el servicio.");
        setStatus("denied");
      }
    });
    return () => { active = false; };
  }, []);

  if (status === "checking") return <p className="status-message" role="status">Verificando acceso…</p>;
  if (status === "denied") return <div className="status-message" role="status"><p>{message}</p><Link href="/admin/users">Volver a usuarios</Link></div>;
  return children;
}
