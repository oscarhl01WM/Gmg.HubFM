import { fireEvent, render, screen } from "@testing-library/react";
import { AppShell } from "@/shared/components/app-shell/app-shell";
import { AppNavigation } from "@/shared/components/app-navigation/app-navigation";

jest.mock("next/navigation", () => ({ usePathname: () => "/", useRouter: () => ({ push: jest.fn(), refresh: jest.fn() }) }));
jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn().mockResolvedValue({ ok: false }) }));

describe("AppShell", () => {
  it("renders the brand, navigation, and page content", () => {
    render(
      <AppShell>
        <h1>Feature content</h1>
      </AppShell>,
    );

    expect(
      screen.getByRole("img", { name: "Fundación Monge" }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole("navigation", { name: "Navegación principal" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Inicio" })).toHaveAttribute(
      "aria-current",
      "page",
    );
    expect(
      screen.getByRole("heading", { name: "Feature content" }),
    ).toBeInTheDocument();
  });

  it("opens the administration submenu for the mock admin", () => {
    render(<AppNavigation isAdmin />);
    const button = screen.getByRole("button", { name: "Administración" });
    expect(button).toHaveAttribute("aria-expanded", "false");
    fireEvent.click(button);
    expect(button).toHaveAttribute("aria-expanded", "true");
    expect(
      screen.getByRole("link", { name: "Sincronización de datos" }),
    ).toHaveAttribute("href", "/admin/synchronization");
  });

  it("hides administration for other users", () => {
    render(<AppNavigation isAdmin={false} />);
    expect(
      screen.queryByRole("button", { name: "Administración" }),
    ).not.toBeInTheDocument();
  });
});
