"use client";

import { useEffect, useState } from "react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { LocalPreviewPanel } from "./local-preview-panel";

export function LocalPreviewAccess() {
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
  return <LocalPreviewPanel />;
}
