import { fireEvent, render, screen } from "@testing-library/react";
import { ActivityTypeSynchronization } from "./activity-type-synchronization";

it("muestra un resumen parcial y el detalle de la propiedad fallida", async () => {
  const client = { start: jest.fn().mockResolvedValue({ status: "partial", total: 2, updated: 1, unchanged: 0, failed: 1,
    errors: [{ internalName: "nivel", code: "unavailable", message: "No se pudo consultar." }] }) };
  render(<ActivityTypeSynchronization client={client} />);
  fireEvent.click(screen.getByRole("button", { name: "Sincronizar tipos" }));
  expect(await screen.findByText("Completada con errores")).toBeInTheDocument();
  expect(screen.getByText(/nivel: No se pudo consultar/)).toBeInTheDocument();
  expect(client.start).toHaveBeenCalledTimes(1);
});

it("indica cuando no hay propiedades para procesar", async () => {
  const client = { start: jest.fn().mockResolvedValue({ status: "empty", total: 0, updated: 0, unchanged: 0, failed: 0, errors: [] }) };
  render(<ActivityTypeSynchronization client={client} />);
  fireEvent.click(screen.getByRole("button", { name: "Sincronizar tipos" }));
  expect(await screen.findByText("No hay propiedades vinculadas para sincronizar.")).toBeInTheDocument();
});

it("muestra errores de conexión sin simular un resultado", async () => {
  const client = { start: jest.fn().mockRejectedValue(new Error("No fue posible iniciar la sincronización.")) };
  render(<ActivityTypeSynchronization client={client} />);
  fireEvent.click(screen.getByRole("button", { name: "Sincronizar tipos" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("No fue posible iniciar la sincronización.");
});

it("impide iniciar otra ejecución mientras espera la respuesta", async () => {
  const client = { start: jest.fn().mockReturnValue(new Promise(() => {})) };
  render(<ActivityTypeSynchronization client={client} />);
  fireEvent.click(screen.getByRole("button", { name: "Sincronizar tipos" }));
  expect(screen.getByRole("button", { name: "Sincronizando…" })).toBeDisabled();
  expect(screen.getByRole("status")).toHaveTextContent("Sincronizando tipos");
});
