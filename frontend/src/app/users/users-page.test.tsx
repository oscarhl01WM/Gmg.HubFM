import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { UsersPage } from "./users-page";
import { apiRequest } from "@/shared/utils/api-client";

jest.mock("@/shared/utils/api-client", () => ({ apiRequest: jest.fn() }));
jest.mock("./coverages-panel", () => ({ CoveragesPanel: () => <div>Panel global de coberturas</div> }));
beforeEach(() => jest.clearAllMocks());

it("does not display administration forms when the API rejects access", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: false } as Response);
  render(<UsersPage />);
  expect(await screen.findByText(/inicia sesión con una cuenta super admin/i)).toBeInTheDocument();
  expect(screen.queryByRole("button", { name: "Crear usuario" })).not.toBeInTheDocument();
});

it("creates a user with a temporary password through the API", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => [] } as Response);
  render(<UsersPage />);
  fireEvent.change(await screen.findByLabelText("Correo electrónico"), { target: { value: "person@example.test" } });
  const form = screen.getByRole("button", { name: "Crear usuario" }).closest("form");
  expect(form).toHaveAttribute("method", "post");
  expect(form).toHaveAttribute("action", "/users");
  expect(screen.getByLabelText("Contraseña temporal")).toHaveAttribute("minlength", "8");
  fireEvent.change(screen.getByLabelText("Contraseña temporal"), { target: { value: "Abcdefg1" } });
  fireEvent.click(screen.getByRole("button", { name: "Crear usuario" }));
  await waitFor(() => expect(apiRequest).toHaveBeenCalledWith("/api/v1/admin/users", expect.objectContaining({ method: "POST" })));
  expect(await screen.findByText(/cuenta creada/i)).toBeInTheDocument();
});

it("reactivates an account with an eight-character temporary password", async () => {
  const user = { id: "user-1", email: "person@example.test", role: "Coordination", status: "Deactivated", mustChangePassword: false };
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => [user] } as Response);
  render(<UsersPage />);

  fireEvent.click(await screen.findByRole("button", { name: "Reactivar" }));
  const form = screen.getByRole("button", { name: "Confirmar reactivación" }).closest("form");
  const password = form?.querySelector('input[name="temporaryPassword"]');
  expect(password).toHaveAttribute("minlength", "8");
  fireEvent.change(password!, { target: { value: "Abcdefg1" } });
  fireEvent.click(screen.getByRole("button", { name: "Confirmar reactivación" }));

  await waitFor(() => expect(apiRequest).toHaveBeenCalledWith(
    "/api/v1/admin/users/user-1/reactivation",
    expect.objectContaining({ method: "POST", body: JSON.stringify({ temporaryPassword: "Abcdefg1" }) }),
  ));
});

it("requires confirmation before granting cross-portfolio editing", async () => {
  const user = { id: "coord-1", email: "coord@example.test", role: "Coordination", status: "Active", mustChangePassword: false, canEditAcrossPortfolios: false };
  const confirm = jest.spyOn(window, "confirm").mockReturnValue(true);
  jest.mocked(apiRequest)
    .mockResolvedValueOnce({ ok: true, json: async () => [user] } as Response)
    .mockResolvedValueOnce({ ok: true } as Response)
    .mockResolvedValueOnce({ ok: true, json: async () => [user] } as Response);
  render(<UsersPage />);

  fireEvent.click(await screen.findByRole("button", { name: "Conceder edición transversal a coord@example.test" }));
  await waitFor(() => expect(apiRequest).toHaveBeenCalledWith(
    "/api/v1/admin/users/coord-1/cross-portfolio-edit",
    expect.objectContaining({ method: "PATCH", body: JSON.stringify({ enabled: true }) }),
  ));
  expect(confirm).toHaveBeenCalled();
  confirm.mockRestore();
});

it("requires confirmation before revoking cross-portfolio editing", async () => {
  const user = { id: "coord-1", email: "coord@example.test", role: "Coordination", status: "Active", mustChangePassword: false, canEditAcrossPortfolios: true };
  jest.spyOn(window, "confirm").mockReturnValue(true);
  jest.mocked(apiRequest)
    .mockResolvedValueOnce({ ok: true, json: async () => [user] } as Response)
    .mockResolvedValueOnce({ ok: true } as Response)
    .mockResolvedValueOnce({ ok: true, json: async () => [user] } as Response);
  render(<UsersPage />);

  fireEvent.click(await screen.findByRole("button", { name: "Retirar edición transversal a coord@example.test" }));
  await waitFor(() => expect(apiRequest).toHaveBeenCalledWith(
    "/api/v1/admin/users/coord-1/cross-portfolio-edit",
    expect.objectContaining({ method: "PATCH", body: JSON.stringify({ enabled: false }) }),
  ));
  jest.restoreAllMocks();
});

it("does not send a permission change when confirmation is cancelled", async () => {
  const user = { id: "coord-1", email: "coord@example.test", role: "Coordination", status: "Active", mustChangePassword: false, canEditAcrossPortfolios: false };
  jest.spyOn(window, "confirm").mockReturnValue(false);
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => [user] } as Response);
  render(<UsersPage />);

  fireEvent.click(await screen.findByRole("button", { name: "Conceder edición transversal a coord@example.test" }));
  expect(apiRequest).toHaveBeenCalledTimes(1);
  expect(apiRequest).not.toHaveBeenCalledWith(expect.stringContaining("cross-portfolio-edit"), expect.anything());
  jest.restoreAllMocks();
});

it("does not offer cross-portfolio editing to inactive or non-coordination accounts", async () => {
  const users = [
    { id: "inactive", email: "inactive@example.test", role: "Coordination", status: "Deactivated", mustChangePassword: false, canEditAcrossPortfolios: false },
    { id: "admin", email: "admin@example.test", role: "SuperAdmin", status: "Active", mustChangePassword: false, canEditAcrossPortfolios: false },
  ];
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => users } as Response);
  render(<UsersPage />);

  await screen.findByText("inactive@example.test");
  expect(screen.queryByRole("button", { name: /edición transversal/i })).not.toBeInTheDocument();
});

it("only opens global coverage management after the users API authorizes access", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => [] } as Response);
  render(<UsersPage />);
  fireEvent.click(await screen.findByRole("button", { name: "Administrar coberturas" }));
  expect(screen.getByText("Panel global de coberturas")).toBeInTheDocument();
});