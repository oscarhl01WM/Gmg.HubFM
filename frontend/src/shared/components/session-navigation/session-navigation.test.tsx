import { fireEvent, render, screen } from "@testing-library/react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { SessionNavigation } from "./session-navigation";

let mockPathname = "/";
jest.mock("next/navigation", () => ({ usePathname: () => mockPathname, useRouter: () => ({ push: jest.fn(), refresh: jest.fn() }) }));
jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));
afterEach(() => { mockPathname = "/"; jest.resetAllMocks(); });

it.each(["SuperAdmin", "Coordination"])("muestra la lista compartida al rol %s", async role => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role, email: "cuenta@example.test", mustChangePassword: false }) } as Response);
  render(<SessionNavigation />);
  expect(await screen.findByRole("link", { name: "Estudiantes" })).toHaveAttribute("href", "/shared/students");
});

it.each(["SuperAdmin", "Coordination"])("solo muestra Usuarios al rol SuperAdmin (%s)", async role => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role, email: "cuenta@example.test", mustChangePassword: false }) } as Response);
  render(<SessionNavigation />);
  const usersLink = await screen.findByRole("link", { name: "Estudiantes" });
  expect(usersLink).toBeInTheDocument();
  if (role === "SuperAdmin") expect(screen.getByRole("link", { name: "Usuarios y coberturas" })).toHaveAttribute("href", "/admin/users");
  else expect(screen.queryByRole("link", { name: "Usuarios y coberturas" })).not.toBeInTheDocument();
});

it("no muestra estudiantes sin sesión", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: false } as Response);
  render(<SessionNavigation />);
  expect(await screen.findByRole("link", { name: "Iniciar sesión" })).toBeInTheDocument();
  expect(screen.queryByRole("link", { name: "Estudiantes" })).not.toBeInTheDocument();
});

it.each(["SuperAdmin", "Coordination"])("restringe el menú de tipos por perfil (%s)", async role => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role, email: "cuenta@example.test", mustChangePassword: false }) } as Response);
  render(<SessionNavigation />);
  await screen.findByRole("link", { name: "Estudiantes" });
  if (role === "SuperAdmin") {
    fireEvent.click(screen.getByRole("button", { name: /Administración/ }));
    expect(screen.getByRole("link", { name: "Tipos de actividad" })).toHaveAttribute("href", "/admin/activity-types");
  } else expect(screen.queryByRole("button", { name: /Administración/ })).not.toBeInTheDocument();
});

it("mantiene abierto Administración y destaca la página al navegar", async () => {
  mockPathname = "/admin/activity-types";
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "SuperAdmin", email: "cuenta@example.test", mustChangePassword: false }) } as Response);
  const { rerender } = render(<SessionNavigation />);
  const types = await screen.findByRole("link", { name: "Tipos de actividad" });
  expect(screen.getByRole("button", { name: /Administración/ })).toHaveAttribute("aria-expanded", "true");
  expect(types).toHaveAttribute("aria-current", "page");
  mockPathname = "/admin/synchronization";
  rerender(<SessionNavigation />);
  expect(screen.getByRole("button", { name: /Administración/ })).toHaveAttribute("aria-expanded", "true");
  expect(screen.getByRole("link", { name: "Sincronización de datos" })).toHaveAttribute("aria-current", "page");
  expect(screen.getByRole("link", { name: "Tipos de actividad" })).not.toHaveAttribute("aria-current");
});

it.each(["SuperAdmin", "Coordination"])("solo muestra Cobertura temporal a Coordinación (%s)", async role => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role, email: "cuenta@example.test", mustChangePassword: false }) } as Response);
  render(<SessionNavigation />);
  await screen.findByRole("link", { name: "Estudiantes" });
  if (role === "Coordination") expect(screen.getByRole("link", { name: "Cobertura temporal" })).toHaveAttribute("href", "/coverage");
  else expect(screen.queryByRole("link", { name: "Cobertura temporal" })).not.toBeInTheDocument();
});

it("no muestra Cobertura temporal con cambio de contraseña pendiente", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "Coordination", email: "cuenta@example.test", mustChangePassword: true }) } as Response);
  render(<SessionNavigation />);
  await screen.findByRole("link", { name: "Cambiar contraseña", hidden: true });
  expect(screen.queryByRole("link", { name: "Cobertura temporal" })).not.toBeInTheDocument();
});
