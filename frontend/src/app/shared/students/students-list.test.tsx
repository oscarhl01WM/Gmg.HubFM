import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { getStudents } from "@/shared/utils/students-api";
import { StudentsList } from "./students-list";

jest.mock("@/shared/utils/students-api", () => ({
  ...jest.requireActual("@/shared/utils/students-api"),
  getStudents: jest.fn(),
}));

const example = { id: "student-1", name: "Nombre de prueba", identification: "ID de prueba", specialty: "Gestión de prueba", coordination: "Coordinadora de prueba" };
afterEach(() => jest.resetAllMocks());

it("muestra los campos solicitados y un enlace al perfil con estado activo inicial", async () => {
  jest.mocked(getStudents).mockResolvedValue({ items: [example], page: 1, totalPages: 1, total: 1 });
  render(<StudentsList />);
  expect(await screen.findByRole("link", { name: "Nombre de prueba" })).toHaveAttribute("href", "/shared/students/student-1");
  expect(screen.getByText("ID de prueba")).toBeInTheDocument();
  expect(screen.getByText("Gestión de prueba")).toBeInTheDocument();
  expect(screen.getByText("Coordinadora de prueba")).toBeInTheDocument();
  expect(getStudents).toHaveBeenCalledWith("Activo", 1);
  expect(screen.queryByRole("button", { name: /editar/i })).not.toBeInTheDocument();
});

it("permite filtrar por estado y muestra el resultado vacío", async () => {
  jest.mocked(getStudents).mockResolvedValue({ items: [], page: 1, totalPages: 0, total: 0 });
  render(<StudentsList />);
  expect(await screen.findByText(/No hay estudiantes/)).toBeInTheDocument();
  fireEvent.change(screen.getByLabelText("Estado"), { target: { value: "Egresado" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Egresado", 1));
  expect(await screen.findByText(/No hay estudiantes/)).toBeInTheDocument();
});

it("muestra campos ausentes y permite reintentar un error de consulta", async () => {
  jest.mocked(getStudents).mockRejectedValueOnce(new Error("Consulta no disponible"))
    .mockResolvedValueOnce({ items: [{ ...example, identification: null }], page: 1, totalPages: 1, total: 1 });
  render(<StudentsList />);
  expect(await screen.findByRole("alert")).toHaveTextContent("Consulta no disponible");
  fireEvent.click(screen.getByRole("button", { name: "Reintentar" }));
  expect(await screen.findByText("No disponible")).toBeInTheDocument();
});
