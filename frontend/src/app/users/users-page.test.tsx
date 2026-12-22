import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { UsersPage } from "./users-page";
import { apiRequest } from "../login/session-client";

jest.mock("../login/session-client", () => ({ apiRequest: jest.fn() }));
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
  fireEvent.change(screen.getByLabelText("Contraseña temporal"), { target: { value: "Temporary secret 123" } });
  fireEvent.click(screen.getByRole("button", { name: "Crear usuario" }));
  await waitFor(() => expect(apiRequest).toHaveBeenCalledWith("/api/v1/admin/users", expect.objectContaining({ method: "POST" })));
  expect(await screen.findByText(/cuenta creada/i)).toBeInTheDocument();
});
