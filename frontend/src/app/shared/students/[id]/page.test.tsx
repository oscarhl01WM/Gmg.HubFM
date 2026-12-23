import type { ReactNode } from "react";
import { render, screen } from "@testing-library/react";
import StudentProfilePage from "./page";

jest.mock("@/shared/components/app-shell/app-shell", () => ({
  AppShell: ({ children }: { children: ReactNode }) => <div>{children}</div>,
}));
jest.mock("./student-profile", () => ({ StudentProfile: () => <div>student profile</div> }));

it("muestra la etiqueta de ficha sin un título duplicado", async () => {
  const page = await StudentProfilePage({ params: Promise.resolve({ id: "student-1" }) });
  render(page);

  expect(screen.getByText("Ficha de estudiante")).toBeInTheDocument();
  expect(screen.getByRole("link", { name: /Volver a estudiantes/ })).toHaveAttribute("href", "/shared/students");
  expect(screen.queryByRole("heading", { name: "Ficha del estudiante" })).not.toBeInTheDocument();
});
