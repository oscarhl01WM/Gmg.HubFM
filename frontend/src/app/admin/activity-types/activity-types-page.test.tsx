import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { ActivityTypesPage } from "./activity-types-page";
import { createActivityType, getActivityType, listActivityTypes, lookupActivityProperty } from "./activity-types-client";

jest.mock("./activity-types-client", () => ({
  createActivityType: jest.fn(), lookupActivityProperty: jest.fn(), listActivityTypes: jest.fn(), getActivityType: jest.fn(),
}));
beforeEach(() => jest.resetAllMocks());

beforeAll(() => {
  Object.defineProperty(HTMLDialogElement.prototype, "showModal", { configurable: true, value: function (this: HTMLDialogElement) { this.setAttribute("open", ""); } });
  Object.defineProperty(HTMLDialogElement.prototype, "close", { configurable: true, value: function (this: HTMLDialogElement) {
    this.removeAttribute("open");
    this.dispatchEvent(new Event("close"));
  } });
});

it("muestra el estado vacío y abre y cierra el diálogo de creación", async () => {
  jest.mocked(listActivityTypes).mockResolvedValue([]);
  render(<ActivityTypesPage />);
  expect(await screen.findByText("Aún no hay tipos de actividad.")).toBeInTheDocument();
  expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  const add = screen.getByRole("button", { name: "Agregar tipo de actividad" });
  fireEvent.click(add);
  expect(screen.getByRole("dialog", { name: "Crear tipo de actividad" })).toBeInTheDocument();
  expect(screen.getByLabelText("Nombre interno de HubSpot")).toHaveFocus();
  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "borrador" } });
  fireEvent.click(screen.getByRole("button", { name: "Cancelar" }));
  expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  expect(add).toHaveFocus();
  fireEvent.click(add);
  expect(screen.getByLabelText("Nombre interno de HubSpot")).toHaveValue("");
});

it("abre el detalle y permite volver al catálogo", async () => {
  jest.mocked(listActivityTypes).mockResolvedValue([{ id: "1", name: "Curso", internalName: "curso", propertyType: "text" }]);
  jest.mocked(getActivityType).mockResolvedValue({ id: "1", name: "Curso", internalName: "curso", propertyType: "text", specialProperties: [
    { id: "p", name: "Nota", propertyType: "text", isLocal: true, isRequiredForCompletion: false },
  ] });
  render(<ActivityTypesPage />);
  expect(await screen.findByRole("table")).toBeInTheDocument();
  expect(screen.getByRole("columnheader", { name: "Nombre interno" })).toBeInTheDocument();
  fireEvent.click(screen.getByRole("button", { name: "Ver detalle de Curso" }));
  expect(await screen.findByText(/Nota · Local · text · Opcional/)).toBeInTheDocument();
  fireEvent.click(screen.getByRole("button", { name: "Volver a tipos" }));
  expect(screen.getByRole("button", { name: "Ver detalle de Curso" })).toBeInTheDocument();
});

it("cierra el diálogo y actualiza el catálogo después de crear", async () => {
  jest.mocked(listActivityTypes).mockResolvedValueOnce([]).mockResolvedValueOnce([{ id: "1", name: "Curso", internalName: "curso", propertyType: "text" }]);
  jest.mocked(lookupActivityProperty).mockResolvedValue({ name: "Curso", internalName: "curso", propertyType: "text" });
  jest.mocked(createActivityType).mockResolvedValue({ id: "1", name: "Curso", internalName: "curso", propertyType: "text", specialProperties: [] });
  render(<ActivityTypesPage />);
  fireEvent.click(await screen.findByRole("button", { name: "Agregar tipo de actividad" }));
  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "curso" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  await screen.findByText("Curso");
  fireEvent.click(screen.getByRole("button", { name: "Crear tipo" }));
  expect(await screen.findByRole("button", { name: "Ver detalle de Curso" })).toBeInTheDocument();
  expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  expect(screen.getByRole("status")).toHaveTextContent("Tipo de actividad creado correctamente");
});

it("no muestra el formulario si falla la autorización", async () => {
  jest.mocked(listActivityTypes).mockRejectedValue(new Error("Inicia sesión con una cuenta Super admin."));
  render(<ActivityTypesPage />);
  await waitFor(() => expect(screen.getByRole("alert")).toHaveTextContent("Super admin"));
  expect(screen.queryByRole("heading", { name: "Crear tipo de actividad" })).not.toBeInTheDocument();
});
