import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { AppShell } from "@/shared/components/app-shell/app-shell";
import { apiRequest } from "@/shared/utils/api-client/api-client";

let mockPathname = "/";
const mockPush = jest.fn();
jest.mock("next/navigation", () => ({ usePathname: () => mockPathname, useRouter: () => ({ push: mockPush, refresh: jest.fn() }) }));
jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));

beforeEach(() => {
  mockPathname = "/";
  jest.clearAllMocks();
  jest.mocked(apiRequest).mockResolvedValue({ ok: false } as Response);
});

describe("AppShell", () => {
  it("renders the brand, navigation, and page content", () => {
    render(
      <AppShell>
        <h1>Feature content</h1>
      </AppShell>,
    );

    expect(screen.getByRole("img", { name: "Fundación Monge" })).toBeInTheDocument();
    expect(screen.getByRole("navigation", { name: "Navegación principal" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Inicio" })).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("heading", { name: "Feature content" })).toBeInTheDocument();
  });

  it("marks Usuarios as current and places account actions in a disclosure", async () => {
    mockPathname = "/admin/users";
    jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ email: "person@example.test", role: "SuperAdmin", mustChangePassword: false }) } as Response);
    render(<AppShell><h1>Usuarios</h1></AppShell>);

    const users = await screen.findByRole("link", { name: "Usuarios y coberturas" });
    expect(users).toHaveAttribute("aria-current", "page");
    expect(screen.getByRole("link", { name: "Inicio" })).not.toHaveAttribute("aria-current");
    const account = screen.getByRole("button", { name: /person@example\.test/i });
    expect(account).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByRole("link", { name: "Cambiar contraseña" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Cerrar sesión" })).not.toBeInTheDocument();

    fireEvent.click(account);
    expect(account).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByRole("link", { name: "Cambiar contraseña" })).toBeVisible();
    expect(screen.getByRole("button", { name: "Cerrar sesión" })).toBeVisible();
    fireEvent.keyDown(account, { key: "Escape" });
    expect(account).toHaveAttribute("aria-expanded", "false");
    expect(account).toHaveFocus();
  });

  it("does not show user administration to Coordinación", async () => {
    jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ email: "person@example.test", role: "Coordination", mustChangePassword: false }) } as Response);
    render(<AppShell><h1>Inicio</h1></AppShell>);
    await screen.findByRole("button", { name: /person@example\.test/i });
    expect(screen.queryByRole("link", { name: "Usuarios y coberturas" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Administración" })).not.toBeInTheDocument();
  });

  it("opens synchronization only for a signed-in Super admin", async () => {
    jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ email: "person@example.test", role: "SuperAdmin", mustChangePassword: false }) } as Response);
    render(<AppShell><h1>Inicio</h1></AppShell>);
    const admin = await screen.findByRole("button", { name: "Administración" });
    expect(admin).toHaveAttribute("aria-expanded", "false");
    fireEvent.click(admin);
    expect(screen.getByRole("link", { name: "Sincronización de datos" })).toHaveAttribute("href", "/admin/synchronization");
  });

  it("closes the authenticated session from the account disclosure", async () => {
    jest.mocked(apiRequest)
      .mockResolvedValueOnce({ ok: true, json: async () => ({ email: "person@example.test", role: "SuperAdmin", mustChangePassword: false }) } as Response)
      .mockResolvedValueOnce({ ok: true } as Response);
    render(<AppShell><h1>Inicio</h1></AppShell>);
    fireEvent.click(await screen.findByRole("button", { name: /person@example\.test/i }));
    fireEvent.click(screen.getByRole("button", { name: "Cerrar sesión" }));
    await waitFor(() => expect(mockPush).toHaveBeenCalledWith("/shared/login"));
    expect(apiRequest).toHaveBeenCalledWith("/api/v1/auth/session", { method: "DELETE" });
  });

  it("keeps account options available when a password change is required", async () => {
    jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ email: "person@example.test", role: "SuperAdmin", mustChangePassword: true }) } as Response);
    render(<AppShell><h1>Cambiar contraseña</h1></AppShell>);
    fireEvent.click(await screen.findByRole("button", { name: /person@example\.test/i }));
    expect(screen.getByRole("link", { name: "Cambiar contraseña" })).toBeVisible();
    expect(screen.getByRole("button", { name: "Cerrar sesión" })).toBeVisible();
    expect(screen.queryByRole("link", { name: "Usuarios y coberturas" })).not.toBeInTheDocument();
  });
});

