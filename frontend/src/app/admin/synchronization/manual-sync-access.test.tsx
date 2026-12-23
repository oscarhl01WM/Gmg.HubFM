import { fireEvent, render, screen } from "@testing-library/react";
import { ManualSyncAccess } from "./manual-sync-access";
import { apiRequest } from "@/shared/utils/api-client/api-client";

jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));

afterEach(() => jest.resetAllMocks());

it("starts the synchronization through the authenticated Hub API", async () => {
  jest.mocked(apiRequest)
    .mockResolvedValueOnce({ ok: true, json: async () => ({ role: "SuperAdmin", mustChangePassword: false }) } as Response)
    .mockResolvedValueOnce({ ok: true, status: 204 } as Response)
    .mockResolvedValueOnce({ ok: true, json: async () => ({ executionId: "run", status: "running" }) } as Response);
  render(<ManualSyncAccess />);
  fireEvent.click(await screen.findByRole("button", { name: "Sincronizar datos" }));
  expect(await screen.findByText("En curso")).toBeInTheDocument();
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/student-synchronizations", { method: "POST" });
});

it("does not offer synchronization to coordination", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "Coordination", mustChangePassword: false }) } as Response);
  render(<ManualSyncAccess />);
  expect(await screen.findByRole("alert")).toHaveTextContent("Super admin");
  expect(screen.queryByRole("button", { name: "Sincronizar datos" })).not.toBeInTheDocument();
});

it("explains when another synchronization is running", async () => {
  jest.mocked(apiRequest)
    .mockResolvedValueOnce({ ok: true, json: async () => ({ role: "SuperAdmin", mustChangePassword: false }) } as Response)
    .mockResolvedValueOnce({ ok: true, status: 204 } as Response)
    .mockResolvedValueOnce({ ok: false, status: 409 } as Response);
  render(<ManualSyncAccess />);
  fireEvent.click(await screen.findByRole("button", { name: "Sincronizar datos" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("Ya hay una sincronización en curso");
});
