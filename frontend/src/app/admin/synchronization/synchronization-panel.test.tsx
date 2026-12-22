import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import {
  SynchronizationPanel,
  type SynchronizationClient,
} from "./synchronization-panel";

describe("SynchronizationPanel", () => {
  it("recovers the latest execution after returning to the page", async () => {
    const client = { start: jest.fn(), get: jest.fn(), latest: jest.fn().mockResolvedValue({ executionId: "previous", status: "running" }) };
    render(<SynchronizationPanel canManage client={client} />);
    expect(await screen.findByText("En curso")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Sincronizar datos" })).toBeDisabled();
  });
  it("does not show the action without the administrative role", () => {
    const client = { start: jest.fn(), get: jest.fn() };
    render(<SynchronizationPanel canManage={false} client={client} />);
    expect(
      screen.queryByRole("button", { name: /sincronizar/i }),
    ).not.toBeInTheDocument();
  });

  it("shows loading and obtains the state through the client", async () => {
    let resolveStart!: (value: {
      executionId: string;
      status: "pending";
    }) => void;
    const client: SynchronizationClient = {
      start: jest.fn(
        () =>
          new Promise((resolve) => {
            resolveStart = resolve;
          }),
      ),
      get: jest.fn().mockResolvedValue({
        executionId: "run",
        status: "completed",
        counts: {
          created: 1,
          contactUpdated: 2,
          unchanged: 3,
          failed: 0,
        },
      }),
    };
    render(<SynchronizationPanel canManage client={client} />);

    fireEvent.click(
      screen.getByRole("button", { name: "Sincronizar datos" }),
    );
    expect(screen.getByRole("status")).toHaveTextContent(
      "Iniciando sincronización",
    );
    resolveStart({ executionId: "run", status: "pending" });
    await screen.findByText("Pendiente");
    fireEvent.click(screen.getByRole("button", { name: "Consultar estado" }));
    expect(await screen.findByText("Completada")).toBeInTheDocument();
    expect(
      screen.getByText("Contactos actualizados").nextSibling,
    ).toHaveTextContent("2");
    expect(client.get).toHaveBeenCalledWith("run");
  });

  it("reports errors without displaying internal details", async () => {
    const client = {
      start: jest.fn().mockRejectedValue(new Error("detalle interno")),
      get: jest.fn(),
    };
    render(<SynchronizationPanel canManage client={client} />);
    fireEvent.click(
      screen.getByRole("button", { name: "Sincronizar datos" }),
    );
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "No se pudo iniciar la sincronización",
    );
    expect(screen.queryByText("detalle interno")).not.toBeInTheDocument();
  });

  it("uses a native keyboard-focusable action and blocks duplicate starts", async () => {
    const client = {
      start: jest
        .fn()
        .mockResolvedValue({ executionId: "run", status: "running" }),
      get: jest.fn(),
    };
    render(<SynchronizationPanel canManage client={client} />);
    const button = screen.getByRole("button", {
      name: "Sincronizar datos",
    });
    button.focus();
    expect(button).toHaveFocus();
    fireEvent.click(button);
    await waitFor(() => expect(button).toBeDisabled());
    expect(client.start).toHaveBeenCalledTimes(1);
  });
});
