import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { ActivityTypeForm } from "./activity-type-form";
import { createActivityType, lookupActivityProperty } from "./activity-types-client";

jest.mock("./activity-types-client", () => ({ createActivityType: jest.fn(), lookupActivityProperty: jest.fn() }));

beforeEach(() => jest.resetAllMocks());

it("busca una propiedad, muestra sus metadatos y guarda la referencia verificada", async () => {
  jest.mocked(lookupActivityProperty).mockResolvedValue({ internalName: "programa", name: "Programa", propertyType: "text" });
  jest.mocked(createActivityType).mockResolvedValue({ id: "tipo", internalName: "programa", name: "Programa", propertyType: "text", specialProperties: [] });
  const onCreated = jest.fn();
  render(<ActivityTypeForm onCreated={onCreated} />);

  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "programa" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  expect(await screen.findByText("Programa")).toBeInTheDocument();
  expect(screen.getByText("text")).toBeInTheDocument();
  fireEvent.click(screen.getByRole("button", { name: "Crear tipo" }));
  await waitFor(() => expect(createActivityType).toHaveBeenCalledWith({ internalName: "programa", specialProperties: [] }));
  expect(await screen.findByRole("status")).toHaveTextContent("Tipo creado");
  expect(onCreated).toHaveBeenCalled();
});

it("impide crear si la búsqueda falla y muestra el error", async () => {
  jest.mocked(lookupActivityProperty).mockRejectedValue(new Error("No se encontró la propiedad solicitada."));
  render(<ActivityTypeForm />);
  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "inexistente" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("No se encontró la propiedad solicitada.");
  expect(screen.getByRole("button", { name: "Crear tipo" })).toBeDisabled();
});

it("descarta los metadatos cuando cambia el nombre buscado", async () => {
  jest.mocked(lookupActivityProperty).mockResolvedValue({ internalName: "primero", name: "Primero", propertyType: "select" });
  render(<ActivityTypeForm />);
  const input = screen.getByLabelText("Nombre interno de HubSpot");
  fireEvent.change(input, { target: { value: "primero" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  expect(await screen.findByText("Primero")).toBeInTheDocument();
  fireEvent.change(input, { target: { value: "segundo" } });
  expect(screen.queryByText("Primero")).not.toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Crear tipo" })).toBeDisabled();
});

it("comunica errores al guardar", async () => {
  jest.mocked(lookupActivityProperty).mockResolvedValue({ internalName: "tipo", name: "Tipo", propertyType: "text" });
  jest.mocked(createActivityType).mockRejectedValue(new Error("El tipo o alguna propiedad ya está en uso."));
  render(<ActivityTypeForm />);
  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "tipo" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  await screen.findByText("Tipo");
  fireEvent.click(screen.getByRole("button", { name: "Crear tipo" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("El tipo o alguna propiedad ya está en uso.");
});

it("incluye propiedades especiales opcionales al crear", async () => {
  jest.mocked(lookupActivityProperty).mockResolvedValue({ internalName: "tipo", name: "Tipo", propertyType: "text" });
  jest.mocked(createActivityType).mockResolvedValue({ id: "1", internalName: "tipo", name: "Tipo", propertyType: "text", specialProperties: [] });
  render(<ActivityTypeForm />);
  fireEvent.change(screen.getByLabelText("Nombre interno de HubSpot"), { target: { value: "tipo" } });
  fireEvent.click(screen.getByRole("button", { name: "Buscar propiedad" }));
  await screen.findByText("Tipo");
  fireEvent.change(screen.getByLabelText("Nombre de la propiedad"), { target: { value: "Observación" } });
  fireEvent.change(screen.getByLabelText("¿Es requerida para completar la actividad?"), { target: { value: "false" } });
  fireEvent.click(screen.getByRole("button", { name: "Agregar propiedad" }));
  fireEvent.click(screen.getByRole("button", { name: "Crear tipo" }));
  await waitFor(() => expect(createActivityType).toHaveBeenCalledWith({ internalName: "tipo", specialProperties: [
    { isLocal: true, name: "Observación", propertyType: "text", isRequiredForCompletion: false },
  ] }));
});
