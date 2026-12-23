import { act, render, screen, fireEvent, waitFor } from "@testing-library/react";
import { OwnedCoverages } from "./owned-coverages";
import { createCoverageClient, CoverageApiError } from "@/shared/coverage/coverage-client";

jest.mock("@/shared/coverage/coverage-client", () => ({ ...jest.requireActual("@/shared/coverage/coverage-client"), createCoverageClient: jest.fn() }));
const mockedClient = jest.mocked(createCoverageClient);

describe("coberturas de mi cartera", () => {
  const list = jest.fn();
  const candidates = jest.fn();
  const create = jest.fn();
  const revoke = jest.fn();
  const changeDates = jest.fn();
  const get = jest.fn();
  const history = jest.fn();
  beforeEach(() => {
    jest.clearAllMocks();
    list.mockResolvedValue({ items: [], page: 1, pageSize: 50, totalCount: 0 });
    candidates.mockResolvedValue({ items: [{ id: "delegate", label: "delegate@example.test" }], page: 1, pageSize: 50, totalCount: 1 });
    create.mockResolvedValue({ id: "coverage" });
    mockedClient.mockReturnValue({ list, candidates, create, revoke, changeDates, get, history } as unknown as ReturnType<typeof createCoverageClient>);
  });

  it("creates a coverage with calendar dates and a session-derived portfolio", async () => {
    render(<OwnedCoverages />);
    const select = await screen.findByLabelText("Persona delegada");
    await screen.findByText("delegate@example.test");
    fireEvent.change(select, { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    await waitFor(() => expect(create).toHaveBeenCalledWith({ delegateAccountId: "delegate", startDate: "2026-12-01", endDate: "2026-12-05" }));
  });

  it("ignores repeated submissions while creation is pending and allows a later creation", async () => {
    let resolveCreation!: (value: { id: string }) => void;
    create.mockImplementationOnce(() => new Promise(resolve => { resolveCreation = resolve; }));
    render(<OwnedCoverages />);
    await screen.findByText("delegate@example.test");
    const fillForm = () => {
      fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
      fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
      fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    };
    fillForm();
    const button = screen.getByRole("button", { name: "Crear cobertura" });
    const form = button.closest("form")!;
    fireEvent.submit(form);
    fireEvent.submit(form);
    expect(create).toHaveBeenCalledTimes(1);
    expect(button).toBeDisabled();
    await act(async () => { resolveCreation({ id: "coverage" }); });
    await waitFor(() => expect(button).toBeEnabled());
    fillForm();
    fireEvent.submit(form);
    await waitFor(() => expect(create).toHaveBeenCalledTimes(2));
  });

  it("allows retrying after creation fails", async () => {
    create.mockRejectedValueOnce(new Error("No se pudo crear."));
    render(<OwnedCoverages />);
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

  it("reports successful creation when refreshing the list fails", async () => {
    list.mockResolvedValueOnce({ items: [], page: 1, pageSize: 50, totalCount: 0 }).mockRejectedValueOnce(new Error("red"));
    render(<OwnedCoverages />);
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-01" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-05" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    expect(await screen.findByText("Cobertura creada, pero no fue posible actualizar la lista.")).toBeInTheDocument();
    expect(create).toHaveBeenCalledTimes(1);
  });

  it("reports a successful date change when refreshing the list fails", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValueOnce({ items: [item], page: 1, pageSize: 50, totalCount: 1 }).mockRejectedValueOnce(new Error("red"));
    changeDates.mockResolvedValue({ ...item, endDate: "2026-12-08" });
    render(<OwnedCoverages />);
    fireEvent.click(await screen.findByRole("button", { name: "Editar fechas" }));
    fireEvent.change(screen.getByLabelText("Nuevo fin"), { target: { value: "2026-12-08" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar fechas" }));
    expect(await screen.findByText("Fechas actualizadas, pero no fue posible actualizar la lista.")).toBeInTheDocument();
    expect(changeDates).toHaveBeenCalledTimes(1);
  });

  it("lets the owner inspect a coverage history with local timestamps", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Revoked", suspended: false, version: "AQ==" };
    list.mockResolvedValue({ items: [item], page: 1, pageSize: 50, totalCount: 1 });
    history.mockResolvedValue({ items: [{ id: "event", action: "Revoked", occurredAtUtc: "2026-01-01T00:00:00Z", actor: item.createdBy, previousStartDate: item.startDate, previousEndDate: item.endDate, newStartDate: item.startDate, newEndDate: item.endDate, securityEventId: "event" }], page: 1, pageSize: 50, totalCount: 1 });
    const localDate = new Date("2026-01-01T00:00:00Z").toLocaleString("es-CR", { dateStyle: "short", timeStyle: "short" });
    render(<OwnedCoverages />);
    fireEvent.click(await screen.findByRole("button", { name: "Ver historial" }));
    expect(await screen.findByText(new RegExp(localDate))).toHaveTextContent("Revocación");
    expect(history).toHaveBeenCalledWith("coverage", 1, 50);
    fireEvent.click(screen.getByRole("button", { name: "Cerrar historial" }));
    expect(screen.queryByRole("heading", { name: "Historial de cobertura" })).not.toBeInTheDocument();
  });

  it("reports an empty list", async () => {
    render(<OwnedCoverages />);
    expect(await screen.findByText("No hay coberturas para tu cartera.")).toBeInTheDocument();
  });
  it("does not revoke when confirmation is cancelled", async () => {
    list.mockResolvedValue({ items: [{ id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" }], page: 1, pageSize: 50, totalCount: 1 });
    const confirm = jest.spyOn(window, "confirm").mockReturnValue(false);
    try {
      render(<OwnedCoverages />);
      fireEvent.click(await screen.findByRole("button", { name: "Revocar" }));
      expect(confirm).toHaveBeenCalledTimes(1);
      expect(revoke).not.toHaveBeenCalled();
    } finally { confirm.mockRestore(); }
  });

  it("does not offer edits for revoked coverage", async () => {
    list.mockResolvedValue({ items: [{ id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Revoked", suspended: false, version: "AQ==" }], page: 1, pageSize: 50, totalCount: 1 });
    render(<OwnedCoverages />);
    await screen.findByText("Revocada");
    expect(screen.queryByRole("button", { name: "Editar fechas" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Revocar" })).not.toBeInTheDocument();
  });

  it("retains the entered dates and requires reload after a conflict", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValue({ items: [item], page: 1, pageSize: 50, totalCount: 1 });
    changeDates.mockRejectedValue(new CoverageApiError(409, "Cambio simultáneo"));
    get.mockResolvedValue({ ...item, endDate: "2026-12-08", version: "Ag==" });
    render(<OwnedCoverages />);
    fireEvent.click(await screen.findByRole("button", { name: "Editar fechas" }));
    fireEvent.change(screen.getByLabelText("Nuevo fin"), { target: { value: "2026-12-10" } });
    fireEvent.click(screen.getByRole("button", { name: "Guardar fechas" }));
    expect(await screen.findByRole("button", { name: "Recargar cobertura" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Guardar fechas" })).toBeDisabled();
    expect(screen.getByLabelText("Nuevo fin")).toHaveValue("2026-12-10");
    fireEvent.click(screen.getByRole("button", { name: "Recargar cobertura" }));
    await waitFor(() => expect(screen.getByRole("button", { name: "Guardar fechas" })).not.toBeDisabled());
    expect(screen.getByLabelText("Nuevo fin")).toHaveValue("2026-12-10");
  });

  it("keeps the current dates visible if the list fails after reloading a conflict", async () => {
    const item = { id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" };
    list.mockResolvedValueOnce({ items: [item], page: 1, pageSize: 50, totalCount: 1 }).mockRejectedValueOnce(new Error("red"));
    changeDates.mockRejectedValueOnce(new CoverageApiError(409, "Cambio simultáneo"));
    get.mockRejectedValueOnce(new Error("red")).mockResolvedValueOnce({ ...item, endDate: "2026-12-08", version: "Ag==" });
    render(<OwnedCoverages />);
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
  it("rejects an inverted range without sending it", async () => {
    render(<OwnedCoverages />);
    await screen.findByText("delegate@example.test");
    fireEvent.change(screen.getByLabelText("Persona delegada"), { target: { value: "delegate" } });
    fireEvent.change(screen.getByLabelText("Fecha de inicio"), { target: { value: "2026-12-10" } });
    fireEvent.change(screen.getByLabelText("Fecha de fin"), { target: { value: "2026-12-01" } });
    fireEvent.click(screen.getByRole("button", { name: "Crear cobertura" }));
    expect(await screen.findByText("Selecciona una persona y un rango de fechas válido.")).toBeInTheDocument();
    expect(create).not.toHaveBeenCalled();
  });

  it("revokes only after confirmation", async () => {
    list.mockResolvedValue({ items: [{ id: "coverage", covered: { id: "owner", label: "owner@example.test" }, delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" }, startDate: "2026-12-01", endDate: "2026-12-05", createdAtUtc: "2026-01-01T00:00:00Z", temporalStatus: "Active", suspended: false, version: "AQ==" }], page: 1, pageSize: 50, totalCount: 1 });
    revoke.mockResolvedValue({});
    const confirm = jest.spyOn(window, "confirm").mockReturnValue(true);
    try {
      render(<OwnedCoverages />);
      fireEvent.click(await screen.findByRole("button", { name: "Revocar" }));
      await waitFor(() => expect(revoke).toHaveBeenCalledWith("coverage", "AQ=="));
    } finally { confirm.mockRestore(); }
  });
  it("keeps the form controls focusable by keyboard", async () => {
    render(<OwnedCoverages />);
    await screen.findByText("delegate@example.test");
    const delegate = screen.getByLabelText("Persona delegada");
    delegate.focus();
    expect(delegate).toHaveFocus();
    const start = screen.getByLabelText("Fecha de inicio");
    start.focus();
    expect(start).toHaveFocus();
  });
});
