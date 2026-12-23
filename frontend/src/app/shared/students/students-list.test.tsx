import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { getStudents, type StudentFilters, type StudentPage } from "@/shared/utils/students-api/students-api";
import { StudentsList } from "./students-list";

jest.mock("@/shared/utils/students-api/students-api", () => ({
  ...jest.requireActual("@/shared/utils/students-api/students-api"),
  getStudents: jest.fn(),
}));

const example = {
  id: "student-1",
  name: "Nombre Apellido de prueba",
  identification: "ID de prueba",
  specialty: "Gestión de prueba",
  coordination: "Coordinadora de prueba",
};
const noTextFilters: StudentFilters = { name: "", identification: "", specialty: "" };

function result(overrides: Partial<StudentPage> = {}): StudentPage {
  return {
    items: [example],
    page: 1,
    totalPages: 1,
    total: 1,
    coordinationOptions: ["Coordinadora de prueba", "Otra coordinación"],
    selectedCoordination: null,
    ...overrides,
  };
}

afterEach(() => jest.resetAllMocks());

it("muestra nombre completo, filtros por columna y estado activo inicial", async () => {
  jest.mocked(getStudents).mockResolvedValue(result());
  render(<StudentsList />);

  expect(await screen.findByRole("link", { name: "Nombre Apellido de prueba" })).toHaveAttribute("href", "/shared/students/student-1");
  expect(screen.getByText("ID de prueba")).toBeInTheDocument();
  expect(screen.getByText("Gestión de prueba")).toBeInTheDocument();
  expect(screen.getByRole("cell", { name: "Coordinadora de prueba" })).toBeInTheDocument();
  expect(screen.getByLabelText("Filtrar por nombre y apellido")).toBeInTheDocument();
  expect(screen.getByLabelText("Filtrar por cédula")).toBeInTheDocument();
  expect(screen.getByLabelText("Filtrar por especialidad")).toBeInTheDocument();
  expect(getStudents).toHaveBeenCalledWith("Activo", 1, noTextFilters, undefined);
  expect(screen.queryByRole("button", { name: /editar/i })).not.toBeInTheDocument();
});

it("mantiene el estado separado y la coordinación seleccionada al cambiar de página", async () => {
  jest.mocked(getStudents).mockResolvedValue(result({ selectedCoordination: "Coordinadora de prueba", totalPages: 2 }));
  render(<StudentsList />);

  expect(await screen.findByLabelText("Filtrar por coordinación")).toHaveValue("Coordinadora de prueba");
  expect(screen.queryByRole("option", { name: "Todas las coordinaciones" })).not.toBeInTheDocument();
  fireEvent.change(screen.getByLabelText("Estado"), { target: { value: "Egresado" } });

  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Egresado", 1, noTextFilters, undefined));
  fireEvent.change(await screen.findByLabelText("Filtrar por coordinación"), { target: { value: "Otra coordinación" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Egresado", 1, noTextFilters, "Otra coordinación"));
  fireEvent.click(await screen.findByRole("button", { name: "Siguiente" }));
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Egresado", 2, noTextFilters, "Otra coordinación"));
});

it("permite elegir otra coordinación y volver a todas cuando no hay filtro inicial", async () => {
  jest.mocked(getStudents).mockResolvedValue(result({ items: [], totalPages: 0, total: 0 }));
  render(<StudentsList />);

  const filter = await screen.findByLabelText("Filtrar por coordinación");
  expect(screen.getByText("No hay estudiantes para los filtros seleccionados.")).toBeInTheDocument();
  expect(screen.getByRole("option", { name: "Todas las coordinaciones" })).toBeInTheDocument();
  fireEvent.change(filter, { target: { value: "Otra coordinación" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Activo", 1, noTextFilters, "Otra coordinación"));
  fireEvent.change(await screen.findByLabelText("Filtrar por coordinación"), { target: { value: "" } });
  await waitFor(() => expect(getStudents).toHaveBeenLastCalledWith("Activo", 1, noTextFilters, ""));
});

it("filtra por columna y reinicia la página sin perder el valor", async () => {
  jest.mocked(getStudents).mockResolvedValue(result({ totalPages: 2 }));
  render(<StudentsList />);

  fireEvent.click(await screen.findByRole("button", { name: "Siguiente" }));
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Activo", 2, noTextFilters, undefined));
  fireEvent.change(await screen.findByLabelText("Filtrar por nombre y apellido"), { target: { value: "Apellido" } });

  await waitFor(() => expect(getStudents).toHaveBeenCalledWith(
    "Activo", 1, { ...noTextFilters, name: "Apellido" }, undefined,
  ));
  expect(screen.getByLabelText("Filtrar por nombre y apellido")).toHaveValue("Apellido");
});

it("limpia todos los filtros y restaura valores iniciales", async () => {
  jest.mocked(getStudents).mockResolvedValue(result({ selectedCoordination: null, totalPages: 2 }));
  render(<StudentsList />);

  fireEvent.change(await screen.findByLabelText("Filtrar por cédula"), { target: { value: "ID de prueba" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith(
    "Activo", 1, { ...noTextFilters, identification: "ID de prueba" }, undefined,
  ));
  fireEvent.change(screen.getByLabelText("Estado"), { target: { value: "Egresado" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith(
    "Egresado", 1, { ...noTextFilters, identification: "ID de prueba" }, undefined,
  ));
  fireEvent.change(await screen.findByLabelText("Filtrar por coordinación"), { target: { value: "Otra coordinación" } });
  await waitFor(() => expect(getStudents).toHaveBeenCalledWith(
    "Egresado", 1, { ...noTextFilters, identification: "ID de prueba" }, "Otra coordinación",
  ));

  fireEvent.click(screen.getByRole("button", { name: "Limpiar filtros" }));

  await waitFor(() => expect(getStudents).toHaveBeenCalledWith("Activo", 1, noTextFilters, undefined));
  expect(screen.getByLabelText("Estado")).toHaveValue("Activo");
  expect(screen.getByLabelText("Filtrar por cédula")).toHaveValue("");
});

it("muestra campos ausentes y permite reintentar un error de consulta", async () => {
  jest.mocked(getStudents).mockRejectedValueOnce(new Error("Consulta no disponible"))
    .mockResolvedValueOnce(result({ items: [{ ...example, identification: null }] }));
  render(<StudentsList />);
  expect(await screen.findByRole("alert")).toHaveTextContent("Consulta no disponible");
  fireEvent.click(screen.getByRole("button", { name: "Reintentar" }));
  expect(await screen.findByText("No disponible")).toBeInTheDocument();
});
