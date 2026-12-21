import Image from "next/image";
import Link from "next/link";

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
          <Image
            className="brand-logo"
            src="/brand/logo-fundacion-monge.png"
            alt="Fundación Monge"
            width={1366}
            height={768}
            priority
          />
          <span className="brand-divider" aria-hidden="true" />
          <span className="product-name">Hub</span>
        </div>
      </header>

      <div className="app-frame">
        <aside className="sidebar">
          <nav aria-label="Navegación principal">
            <Link className="nav-link" href="/" aria-current="page">
              Inicio
            </Link>
          </nav>
        </aside>

        <main className="main-content" id="main-content">
          {children}
        </main>
      </div>
    </div>
  );
}

