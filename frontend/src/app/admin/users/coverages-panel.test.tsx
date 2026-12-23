import { act, render, screen, fireEvent, waitFor } from "@testing-library/react";
import { CoveragesPanel } from "./coverages-panel";
import { createCoverageClient, CoverageApiError } from "@/shared/coverage/coverage-client";

jest.mock("@/shared/coverage/coverage-client", () => ({ ...jest.requireActual("@/shared/coverage/coverage-client"), createCoverageClient: jest.fn() }));
const mockedClient = jest.mocked(createCoverageClient);

describe("administración global de coberturas", () => {
  const list = jest.fn(); const candidates = jest.fn(); const create = jest.fn(); const revoke = jest.fn(); const history = jest.fn(); const changeDates = jest.fn(); const get = jest.fn();
  beforeEach(() => {
    jest.clearAllMocks();
    list.mockResolvedValue({ items: [], page: 1, pageSize: 50, totalCount: 0 });
    candidates.mockImplementation(async (purpose: string) => ({ items: purpose === "owner" ? [{ id: "owner", label: "owner@example.test" }] : [{ id: "delegate", label: "delegate@example.test" }], page: 1, pageSize: 50, totalCount: 1 }));
    create.mockResolvedValue({ id: "coverage" });
    mockedClient.mockReturnValue({ list, candidates, create, revoke, history, changeDates, get } as unknown as ReturnType<typeof createCoverageClient>);
  });
  it("creates a coverage for the selected portfolio", async () => {
    render(<CoveragesPanel />);
    await screen.findByText("owner@example.test");
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    await waitFor(() => expect(create).toHaveBeenCalledWith({ coveredAccountId: "owner", delegateAccountId: "delegate", startDate: "2026-12-01", endDate: "2026-12-05" }));
  });
  it("ignores repeated submissions while creating and permits another after completion", async () => {
    let resolveCreation!: (value: { id: string }) => void;
    create.mockImplementationOnce(() => new Promise(resolve => { resolveCreation = resolve; }));
    render(<CoveragesPanel />);
    await screen.findByText("owner@example.test");
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    const button = screen.getByRole("button", { name: "Crear cobertura" });
    const form = button.closest("form")!;
    fireEvent.submit(form);
    fireEvent.submit(form);
    expect(create).toHaveBeenCalledTimes(1);
    expect(button).toBeDisabled();
    await act(async () => { resolveCreation({ id: "coverage" }); });
    await waitFor(() => expect(button).toBeEnabled());
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    fireEvent.submit(form);
    await waitFor(() => expect(create).toHaveBeenCalledTimes(2));
  });
  it("allows retrying a failed global creation", async () => {
    create.mockRejectedValueOnce(new Error("No se pudo crear."));
    render(<CoveragesPanel />);
    await screen.findByText("owner@example.test");
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    const button = screen.getByRole("button", { name: "Crear cobertura" });
    fireEvent.click(button);
    expect(await screen.findByText("No se pudo crear.")).toBeInTheDocument();
    expect(button).toBeEnabled();
    fireEvent.click(button);
    await waitFor(() => expect(create).toHaveBeenCalledTimes(2));
  });
  it("reports successful creation if the global list cannot be refreshed", async () => {
    list.mockResolvedValueOnce({ items: [], page: 1, pageSize: 50, totalCount: 0 }).mockRejectedValueOnce(new Error("red"));
    render(<CoveragesPanel />);
    await screen.findByText("owner@example.test");
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    expect(await screen.findByText("Cobertura creada, pero no fue posible actualizar la lista.")).toBeInTheDocument();
    expect(create).toHaveBeenCalledTimes(1);
  });
  it("shows empty global list", async () => {
    render(<CoveragesPanel />);
    expect(await screen.findByText("No hay coberturas registradas.")).toBeInTheDocument();
  });
  it("does not revoke if confirmation is cancelled", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValue({ items: [item], page: 1, pageSize: 50, totalCount: 1 });
    const confirm = jest.spyOn(window, "confirm").mockReturnValue(false);
    try { render(<CoveragesPanel />); fireEvent.click(await screen.findByRole("button", { name: "Revocar" })); expect(revoke).not.toHaveBeenCalled(); }
    finally { confirm.mockRestore(); }
  });
  it("reports a successful revocation when refreshing the list fails", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValueOnce({ items: [item], page: 1, pageSize: 50, totalCount: 1 }).mockRejectedValueOnce(new Error("red"));
    revoke.mockResolvedValue({ ...item, temporalStatus: "Revoked" });
    const confirm = jest.spyOn(window, "confirm").mockReturnValue(true);
    try {
      render(<CoveragesPanel />);
      fireEvent.click(await screen.findByRole("button", { name: "Revocar" }));
      expect(await screen.findByText("Cobertura revocada, pero no fue posible actualizar la lista.")).toBeInTheDocument();
      expect(revoke).toHaveBeenCalledTimes(1);
    } finally { confirm.mockRestore(); }
  });
  it("shows the administrative history", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValue({ items: [item], page: 1, pageSize: 50, totalCount: 1 });
    history.mockResolvedValue({ items: [{ id: "event", action: "DatesChanged", occurredAtUtc: "2026-01-01T00:00:00Z", actor: { id: "admin", label: "admin@example.test" }, previousStartDate: "2026-12-01", previousEndDate: "2026-12-04", newStartDate: "2026-12-01", newEndDate: "2026-12-05", securityEventId: "event" }], page: 1, pageSize: 50, totalCount: 1 });
    render(<CoveragesPanel />);
    fireEvent.click(await screen.findByRole("button", { name: "Ver historial" }));
    expect(await screen.findByText(/Cambio de fechas/)).toBeInTheDocument();
  });
  it("preserves edited dates and requires reload after 409", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValue({ items: [item], page: 1, pageSize: 50, totalCount: 1 });
    changeDates.mockRejectedValue(new CoverageApiError(409, "Conflicto"));
    get.mockResolvedValue({ ...item, version: "Ag==" });
    render(<CoveragesPanel />);
    fireEvent.click(await screen.findByRole("button", { name: "Editar fechas" }));
    fireEvent.change(screen.getByLabelText("Nuevo fin"), { target: { value: "2026-12-10" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar fechas" }));
    expect(await screen.findByRole("button", { name: "Recargar cobertura" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Guardar fechas" })).toBeDisabled();
    expect(screen.getByLabelText("Nuevo fin")).toHaveValue("2026-12-10");
  });
  it("shows the refreshed dates when the global list fails after a conflict", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValueOnce({ items: [item], page: 1, pageSize: 50, totalCount: 1 }).mockRejectedValueOnce(new Error("red"));
    changeDates.mockRejectedValueOnce(new CoverageApiError(409, "Conflicto"));
    get.mockRejectedValueOnce(new Error("red")).mockResolvedValueOnce({ ...item, endDate: "2026-12-08", version: "Ag==" });
    render(<CoveragesPanel />);
    fireEvent.click(await screen.findByRole("button", { name: "Editar fechas" }));
    fireEvent.change(screen.getByLabelText("Nuevo fin"), { target: { value: "2026-12-10" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar fechas" }));
    fireEvent.click(await screen.findByRole("button", { name: "Recargar cobertura" }));
    expect(await screen.findByText("No fue posible recargar la cobertura.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Guardar fechas" })).toBeDisabled();
    fireEvent.click(screen.getByRole("button", { name: "Recargar cobertura" }));
    expect(await screen.findByText("La cobertura se recargó, pero no fue posible actualizar la lista. Revisa las fechas consultadas antes de guardar.")).toBeInTheDocument();
    expect(screen.getByText("Fechas consultadas: 2026-12-01 a 2026-12-08")).toBeInTheDocument();
    expect(screen.getByLabelText("Nuevo fin")).toHaveValue("2026-12-10");
    expect(screen.getByRole("button", { name: "Guardar fechas" })).toBeEnabled();
    changeDates.mockResolvedValueOnce({ ...item, endDate: "2026-12-10", version: "Aw==" });
    fireEvent.click(screen.getByRole("button", { name: "Guardar fechas" }));
    await waitFor(() => expect(changeDates).toHaveBeenLastCalledWith("coverage", { startDate: "2026-12-01", endDate: "2026-12-10", version: "Ag==" }));
  });
  it("does not create a coverage when dates are inverted", async () => {
    render(<CoveragesPanel />);
    await screen.findByText("owner@example.test");
    fireEvent.change(screen.getByLabelText("Coordinación cubierta"), { target: { value: "owner" } });
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-10" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-01" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    expect(await screen.findByText("Selecciona las coordinaciones y un rango válido.")).toBeInTheDocument();
    expect(create).not.toHaveBeenCalled();
  });
});
