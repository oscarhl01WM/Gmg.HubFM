import { render, screen } from "@testing-library/react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { SessionNavigation } from "./session-navigation";

jest.mock("next/navigation", () => ({ usePathname: () => "/", useRouter: () => ({ push: jest.fn(), refresh: jest.fn() }) }));
jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));
afterEach(() => jest.resetAllMocks());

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
  if (role === "SuperAdmin") expect(screen.getByRole("link", { name: "Usuarios" })).toHaveAttribute("href", "/admin/users");
  else expect(screen.queryByRole("link", { name: "Usuarios" })).not.toBeInTheDocument();
});

it("no muestra estudiantes sin sesión", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: false } as Response);
  render(<SessionNavigation />);
  expect(await screen.findByRole("link", { name: "Iniciar sesión" })).toBeInTheDocument();
  expect(screen.queryByRole("link", { name: "Estudiantes" })).not.toBeInTheDocument();
});
