import { render, screen } from "@testing-library/react";
import ForgotPasswordPage from "./page";

jest.mock("next/navigation", () => ({ usePathname: () => "/shared/forgot-password", useRouter: () => ({ push: jest.fn(), refresh: jest.fn() }) }));

it("shows the recovery placeholder without offering a working email action", () => {
  render(<ForgotPasswordPage />);
  expect(screen.getByText(/recuperación por correo todavía no está disponible/i)).toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Enviar enlace" })).toBeDisabled();
});
