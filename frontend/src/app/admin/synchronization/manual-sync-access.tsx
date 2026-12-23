"use client";

import { useEffect, useState } from "react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { createSynchronizationClient } from "./synchronization-client";
import { SynchronizationError, SynchronizationPanel } from "./synchronization-panel";

const client = createSynchronizationClient(async (path, method) => {
  const response = await apiRequest(path, { method });
  if (response.status === 409) throw new SynchronizationError("Ya hay una sincronización en curso.");
  if (response.status === 401 || response.status === 403) throw new SynchronizationError("Inicia sesión con una cuenta Super admin autorizada.");
  if (!response.ok) throw new Error("No fue posible consultar la sincronización.");
  if (response.status === 204) return null;
  return response.json();
});

export function ManualSyncAccess() {
  const [access, setAccess] = useState<"checking" | "allowed" | "denied">("checking");
  useEffect(() => {
    let active = true;
    void apiRequest("/api/v1/auth/session")
      .then(async response => response.ok ? response.json() : null)
      .then(session => {
        if (active) setAccess(session?.role === "SuperAdmin" && !session?.mustChangePassword ? "allowed" : "denied");
      })
      .catch(() => { if (active) setAccess("denied"); });
    return () => { active = false; };
  }, []);

  if (access === "checking") return <p role="status">Comprobando acceso…</p>;
  if (access === "denied") return <p role="alert">Esta opción requiere una cuenta Super admin autorizada.</p>;
  return <SynchronizationPanel canManage client={client} />;
}
