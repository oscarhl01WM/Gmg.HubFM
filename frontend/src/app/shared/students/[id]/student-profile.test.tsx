import { fireEvent, render, screen } from "@testing-library/react";
import { getStudent } from "@/shared/utils/students-api/students-api";
import { StudentProfile } from "./student-profile";

jest.mock("@/shared/utils/students-api/students-api", () => ({
  ...jest.requireActual("@/shared/utils/students-api/students-api"),
  getStudent: jest.fn(),
}));
afterEach(() => jest.resetAllMocks());

it("presenta la ficha de solo lectura y sus campos de contacto", async () => {
  jest.mocked(getStudent).mockResolvedValue({ id: "student-1", name: "Nombre Apellido de prueba", identification: null,
    specialty: "Gestión de prueba", coordination: "Coordinadora de prueba", email: "persona@example.test", phone: "8000" });
  render(<StudentProfile id="student-1" />);
  expect(await screen.findByRole("heading", { level: 1, name: "Nombre Apellido de prueba" })).toBeInTheDocument();
  expect(screen.getByText("No disponible")).toBeInTheDocument();
  expect(screen.getByText("Gestión de prueba")).toBeInTheDocument();
  expect(screen.getByText("Coordinadora de prueba")).toBeInTheDocument();
  expect(screen.getByText("Coordinación").closest("div")).toContainElement(screen.getByText("Coordinadora de prueba"));
  expect(screen.getByText("Correo")).toBeInTheDocument();
  expect(screen.getByText("persona@example.test")).toBeInTheDocument();
  expect(screen.getByText("Teléfono")).toBeInTheDocument();
  expect(screen.getByText("8000")).toBeInTheDocument();
  expect(screen.queryByRole("button", { name: /editar/i })).not.toBeInTheDocument();
  expect(screen.queryByText(/Datos de HubSpot · solo lectura/i)).not.toBeInTheDocument();
  expect(screen.queryByText(/Consulta de contacto en HubSpot · solo lectura/i)).not.toBeInTheDocument();
});

it("muestra errores y permite reintentar", async () => {
  jest.mocked(getStudent).mockRejectedValueOnce(new Error("No disponible"))
    .mockResolvedValueOnce({ id: "student-1", name: "Nombre recuperado", identification: null, specialty: null,
      coordination: null, email: null, phone: null });
  render(<StudentProfile id="student-1" />);
  expect(await screen.findByRole("alert")).toHaveTextContent("No disponible");
  fireEvent.click(screen.getByRole("button", { name: "Reintentar" }));
  expect(await screen.findByText("Nombre recuperado")).toBeInTheDocument();
});
