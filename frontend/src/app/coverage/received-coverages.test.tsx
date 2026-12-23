import { render, screen } from "@testing-library/react";
import { ReceivedCoverages } from "./received-coverages";
import { createCoverageClient } from "@/shared/coverage/coverage-client";

jest.mock("@/shared/coverage/coverage-client", () => ({ ...jest.requireActual("@/shared/coverage/coverage-client"), createCoverageClient: jest.fn() }));
const mockedClient = jest.mocked(createCoverageClient);

describe("coberturas recibidas", () => {
  afterEach(() => jest.clearAllMocks());
  it("shows covered coordinator, creator, dates and state without mutation controls", async () => {
    const list = jest.fn().mockResolvedValue({ items: [{ id: "item", covered: { id: "owner", label: "owner@example.test" },
      delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "admin", label: "admin@example.test" },
      startDate: "2026-12-20", endDate: "2026-12-25", createdAtUtc: "2026-12-01T00:00:00Z", temporalStatus: "Active", suspended: true }], page: 1, pageSize: 50, totalCount: 1 });
    mockedClient.mockReturnValue({ list } as unknown as ReturnType<typeof createCoverageClient>);
    render(<ReceivedCoverages />);
    expect(await screen.findByText("owner@example.test")).toBeInTheDocument();
    expect(screen.getByText("admin@example.test")).toBeInTheDocument();
    expect(screen.getByText(/Suspendida/)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /revocar|editar/i })).not.toBeInTheDocument();
  });
  it("shows an informative empty state", async () => {
    mockedClient.mockReturnValue({ list: jest.fn().mockResolvedValue({ items: [], page: 1, pageSize: 50, totalCount: 0 }) } as unknown as ReturnType<typeof createCoverageClient>);
    render(<ReceivedCoverages />);
    expect(await screen.findByText("No tienes coberturas recibidas.")).toBeInTheDocument();
  });
  it.each([["Scheduled", "Programada"], ["Active", "Vigente"], ["Expired", "Vencida"], ["Revoked", "Revocada"]])("shows %s status", async (status, label) => {
    const list = jest.fn().mockResolvedValue({ items: [{ id: "item", covered: { id: "owner", label: "owner@example.test" },
      delegate: { id: "delegate", label: "delegate@example.test" }, createdBy: { id: "owner", label: "owner@example.test" },
      startDate: "2026-12-20", endDate: "2026-12-25", createdAtUtc: "2026-12-01T00:00:00Z", temporalStatus: status, suspended: false }], page: 1, pageSize: 50, totalCount: 1 });
    mockedClient.mockReturnValue({ list } as unknown as ReturnType<typeof createCoverageClient>);
    render(<ReceivedCoverages />);
    expect(await screen.findByText(label)).toBeInTheDocument();
  });
});
