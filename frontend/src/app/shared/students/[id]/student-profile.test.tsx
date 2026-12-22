import { fireEvent, render, screen } from "@testing-library/react";
import { getStudent } from "@/shared/utils/students-api";
import { StudentProfile } from "./student-profile";

jest.mock("@/shared/utils/students-api", () => ({
  ...jest.requireActual("@/shared/utils/students-api"),
  getStudent: jest.fn(),
}));
afterEach(() => jest.resetAllMocks());

it("presenta la ficha de solo lectura y sus campos disponibles", async () => {
  jest.mocked(getStudent).mockResolvedValue({ id: "student-1", name: "Nombre de prueba", identification: null, specialty: "Gestión de prueba", coordination: "Coordinadora de prueba" });
  render(<StudentProfile id="student-1" />);
  expect(await screen.findByText("Nombre de prueba")).toBeInTheDocument();
  expect(screen.getByText("No disponible")).toBeInTheDocument();
  expect(screen.getByText("Gestión de prueba")).toBeInTheDocument();
  expect(screen.getByText("Coordinadora de prueba")).toBeInTheDocument();
  expect(screen.getByRole("link", { name: /Volver a estudiantes/ })).toHaveAttribute("href", "/shared/students");
  expect(screen.queryByRole("button", { name: /editar/i })).not.toBeInTheDocument();
});

it("muestra errores y permite reintentar", async () => {
  jest.mocked(getStudent).mockRejectedValueOnce(new Error("No disponible"))
    .mockResolvedValueOnce({ id: "student-1", name: "Nombre recuperado", identification: null, specialty: null, coordination: null });
  render(<StudentProfile id="student-1" />);
  expect(await screen.findByRole("alert")).toHaveTextContent("No disponible");
  fireEvent.click(screen.getByRole("button", { name: "Reintentar" }));
  expect(await screen.findByText("Nombre recuperado")).toBeInTheDocument();
});
