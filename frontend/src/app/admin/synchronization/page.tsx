import { notFound } from "next/navigation";
import { AppShell } from "@/shared/components/app-shell";
import { LocalPreviewPanel } from "./local-preview-panel";

export default function SynchronizationPage() {
  if (process.env.NODE_ENV !== "development") notFound();

  return (
    <AppShell>
      <div className="page-heading">
        <p className="eyebrow">Administración</p>
        <h1>Sincronización de datos</h1>
      </div>
      <LocalPreviewPanel />
    </AppShell>
  );
}
