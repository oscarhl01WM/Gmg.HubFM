import { AppShell } from "@/shared/ui/app-shell";

export default function HomePage() {
  return (
    <AppShell>
      <div className="page-heading">
        <p className="eyebrow">Hub Fundación Monge</p>
        <h1>Inicio</h1>
      </div>

      <section className="panel welcome-panel" aria-labelledby="welcome-title">
        <h2 id="welcome-title">Área de trabajo</h2>
        <p>Las funciones del Hub se incorporarán gradualmente.</p>
      </section>
    </AppShell>
  );
}

