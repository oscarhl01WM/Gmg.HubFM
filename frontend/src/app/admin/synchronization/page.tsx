import { AppShell } from "@/shared/components/app-shell/app-shell";
import { SynchronizationTabs } from "./synchronization-tabs";

export default function SynchronizationPage() {
  return (
    <AppShell>
      <div className="page-heading">
        <p className="eyebrow">Administración</p>
        <h1>Sincronización de datos</h1>
      </div>
      <SynchronizationTabs studentsAvailable={process.env.NODE_ENV === "development"} />
    </AppShell>
  );
}
