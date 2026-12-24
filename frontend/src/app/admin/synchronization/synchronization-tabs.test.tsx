import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { apiRequest } from "@/shared/utils/api-client/api-client";
import { SynchronizationTabs } from "./synchronization-tabs";

jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));
jest.mock("./manual-sync-access", () => ({ ManualSyncAccess: () => <p>Proceso de estudiantes</p> }));
jest.mock("./local-preview-access", () => ({ LocalPreviewAccess: () => <p>Vista previa local</p> }));
afterEach(() => jest.resetAllMocks());

it("sincroniza tipos sin iniciar estudiantes y permite cambiar de pestaña con teclado", async () => {
  jest.mocked(apiRequest).mockImplementation(async path => path === "/api/v1/auth/session"
    ? { ok: true, json: async () => ({ role: "SuperAdmin", mustChangePassword: false }) } as Response
    : { ok: true, json: async () => ({ status: "empty", total: 0, updated: 0, unchanged: 0, failed: 0, errors: [] }) } as Response);
  render(<SynchronizationTabs studentsAvailable />);
  const types = await screen.findByRole("tab", { name: "Tipos de actividad" });
  fireEvent.click(screen.getByRole("button", { name: "Sincronizar tipos" }));
  expect(await screen.findByText("No hay propiedades vinculadas para sincronizar.")).toBeInTheDocument();
  expect(jest.mocked(apiRequest).mock.calls.map(call => call[0])).not.toContain("/api/v1/student-synchronizations");
  fireEvent.keyDown(types, { key: "ArrowRight" });
  expect(screen.getByRole("tab", { name: "Estudiantes" })).toHaveFocus();
  expect(screen.getByText("Proceso de estudiantes")).toBeInTheDocument();
});

it("muestra estudiantes como no disponible fuera de desarrollo", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "SuperAdmin", mustChangePassword: false }) } as Response);
  render(<SynchronizationTabs studentsAvailable={false} />);
  fireEvent.click(await screen.findByRole("tab", { name: "Estudiantes" }));
  expect(screen.getByText("La sincronización de estudiantes no está disponible en este ambiente.")).toBeInTheDocument();
  expect(apiRequest).not.toHaveBeenCalledWith("/api/v1/student-synchronizations", expect.anything());
});

it("restringe la pantalla a Super admin", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "Coordination", mustChangePassword: false }) } as Response);
  render(<SynchronizationTabs studentsAvailable />);
  await waitFor(() => expect(screen.getByRole("alert")).toHaveTextContent("Super admin"));
  expect(screen.queryByRole("tablist")).not.toBeInTheDocument();
});
