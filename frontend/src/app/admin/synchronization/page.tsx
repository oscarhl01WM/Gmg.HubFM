import { notFound } from "next/navigation";
import { AppShell } from "@/shared/components/app-shell/app-shell";
import { LocalPreviewAccess } from "./local-preview-access";
import { ManualSyncAccess } from "./manual-sync-access";

export default function SynchronizationPage() {
  if (process.env.NODE_ENV !== "development") notFound();

  return (
    <AppShell>
      <div className="page-heading">
        <p className="eyebrow">Administración</p>
        <h1>Sincronización de datos</h1>
      </div>
      <ManualSyncAccess />
      <div style={{ marginTop: "1.5rem" }}><LocalPreviewAccess /></div>
    </AppShell>
  );
}
