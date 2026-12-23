import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { LoginForm } from "./login-form";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { renderToStaticMarkup } from "react-dom/server";

const push = jest.fn();
jest.mock("next/navigation", () => ({ useRouter: () => ({ push, refresh: jest.fn() }) }));
jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));

beforeEach(() => jest.clearAllMocks());

it("keeps credentials out of the URL before JavaScript loads", () => {
  const html = renderToStaticMarkup(<LoginForm />);
  const documentFragment = document.createElement("div");
  documentFragment.innerHTML = html;
  const form = documentFragment.querySelector("form");
  expect(form).toHaveAttribute("method", "post");
  expect(form).toHaveAttribute("action", "/shared/login");
  expect(form?.querySelector('button[type="submit"]')).toBeDisabled();
});

it("requires changing a temporary password before continuing", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "Coordination", mustChangePassword: true }) } as Response);
  render(<LoginForm />);
  fireEvent.change(screen.getByLabelText("Correo electrónico"), { target: { value: "person@example.test" } });
  fireEvent.change(screen.getByLabelText("Contraseña"), { target: { value: "Synthetic password 123" } });
  fireEvent.click(screen.getByRole("button", { name: "Ingresar" }));
  await waitFor(() => expect(push).toHaveBeenCalledWith("/shared/change-password"));
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/auth/session", {
    method: "POST",
    body: JSON.stringify({ email: "person@example.test", password: "Synthetic password 123" }),
  });
});

it("shows a neutral error when sign in fails", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: false } as Response);
  render(<LoginForm />);
  fireEvent.change(screen.getByLabelText("Correo electrónico"), { target: { value: "person@example.test" } });
  fireEvent.change(screen.getByLabelText("Contraseña"), { target: { value: "incorrect" } });
  fireEvent.click(screen.getByRole("button", { name: "Ingresar" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("No fue posible iniciar sesión");
  expect(push).not.toHaveBeenCalled();
});
