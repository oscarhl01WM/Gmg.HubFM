import Image from "next/image";
import { SessionNavigation } from "@/shared/components/session-navigation/session-navigation";

type AppShellProps = Readonly<{
  children: React.ReactNode;
}>;

export function AppShell({ children }: AppShellProps) {
  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">
        Saltar al contenido
      </a>

      <header className="topbar">
        <div className="brand-lockup">
          <span className="brand-logo-frame">
            <Image
              className="brand-logo"
              src="/brand/logo-fundacion-monge.png"
              alt="Fundación Monge"
              width={1366}
              height={768}
              priority
              unoptimized
            />
          </span>
          <span className="brand-divider" aria-hidden="true" />
          <span className="product-name">Hub</span>
        </div>
      </header>

      <div className="app-frame">
        <aside className="sidebar">
          <nav aria-label="Navegación principal">
            <SessionNavigation />
          </nav>
        </aside>

        <main className="main-content" id="main-content">
          {children}
        </main>
      </div>
    </div>
  );
}
