import { render, screen } from "@testing-library/react";
import { AppShell } from "@/shared/ui/app-shell";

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
});

