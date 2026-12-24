"use client";

import { useEffect, useId, useRef, useState } from "react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { createActivityTypeSynchronizationClient } from "./activity-type-synchronization-client";
import { ActivityTypeSynchronization } from "./activity-type-synchronization";
import { LocalPreviewAccess } from "./local-preview-access";
import { ManualSyncAccess } from "./manual-sync-access";
import styles from "./synchronization-tabs.module.css";

const typesClient = createActivityTypeSynchronizationClient(async (path, method) => {
  const response = await apiRequest(path, { method });
  if (response.status === 401 || response.status === 403) throw new Error("Inicia sesión con una cuenta Super admin autorizada.");
  if (!response.ok) throw new Error("No fue posible sincronizar los tipos de actividad.");
  return response.json();
});

export function SynchronizationTabs({ studentsAvailable }: { studentsAvailable: boolean }) {
  const [access, setAccess] = useState<"checking" | "allowed" | "denied">("checking");
  const [tab, setTab] = useState<"types" | "students">("types");
  const id = useId();
  const typesTab = useRef<HTMLButtonElement>(null);
  const studentsTab = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    let active = true;
    void apiRequest("/api/v1/auth/session").then(async response => response.ok ? response.json() : null)
      .then(session => { if (active) setAccess(session?.role === "SuperAdmin" && !session?.mustChangePassword ? "allowed" : "denied"); })
      .catch(() => { if (active) setAccess("denied"); });
    return () => { active = false; };
  }, []);

  if (access === "checking") return <p role="status">Comprobando acceso…</p>;
  if (access === "denied") return <p role="alert">Esta opción requiere una cuenta Super admin autorizada.</p>;
  function handleTabKey(event: React.KeyboardEvent<HTMLButtonElement>) {
    if (!["ArrowLeft", "ArrowRight", "Home", "End"].includes(event.key)) return;
    event.preventDefault();
    const next = event.key === "Home" ? "types" : event.key === "End" ? "students" : tab === "types" ? "students" : "types";
    setTab(next);
    (next === "types" ? typesTab : studentsTab).current?.focus();
  }
  return <>
    <div className={styles.tabs} role="tablist" aria-label="Seleccionar sincronización">
      <button className={styles.tab} ref={typesTab} type="button" role="tab" id={`${id}-types`} aria-controls={`${id}-panel`} aria-selected={tab === "types"} tabIndex={tab === "types" ? 0 : -1} onClick={() => setTab("types")} onKeyDown={handleTabKey}>Tipos de actividad</button>
      <button className={styles.tab} ref={studentsTab} type="button" role="tab" id={`${id}-students`} aria-controls={`${id}-panel`} aria-selected={tab === "students"} tabIndex={tab === "students" ? 0 : -1} onClick={() => setTab("students")} onKeyDown={handleTabKey}>Estudiantes</button>
    </div>
    <div className={styles.panel} role="tabpanel" id={`${id}-panel`} aria-labelledby={`${id}-${tab}`}>
    {tab === "types" ? <ActivityTypeSynchronization client={typesClient} /> : studentsAvailable ? <>
      <ManualSyncAccess />
      <div style={{ marginTop: "1.5rem" }}><LocalPreviewAccess /></div>
    </> : <p>La sincronización de estudiantes no está disponible en este ambiente.</p>}
    </div>
  </>;
}
