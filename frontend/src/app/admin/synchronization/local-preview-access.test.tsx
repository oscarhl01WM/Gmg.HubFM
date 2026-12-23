import { render, screen } from "@testing-library/react";
import { LocalPreviewAccess } from "./local-preview-access";
import { apiRequest } from "@/shared/utils/api-client/api-client";

jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));
jest.mock("./local-preview-panel", () => ({ LocalPreviewPanel: () => <div>Lectura habilitada</div> }));

afterEach(() => jest.resetAllMocks());

it("enables the panel only for a Super admin with a current session", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ role: "SuperAdmin", mustChangePassword: false }) } as Response);
  render(<LocalPreviewAccess />);
  expect(await screen.findByText("Lectura habilitada")).toBeInTheDocument();
});

it.each([{ role: "Coordination", mustChangePassword: false }, { role: "SuperAdmin", mustChangePassword: true }])
  ("denies the panel when the session lacks permission", async (session) => {
    jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => session } as Response);
    render(<LocalPreviewAccess />);
    expect(await screen.findByRole("alert")).toHaveTextContent("Super admin autorizada");
    expect(screen.queryByText("Lectura habilitada")).not.toBeInTheDocument();
  });

it("denies access when the session cannot be checked", async () => {
  jest.mocked(apiRequest).mockRejectedValue(new Error("network"));
  render(<LocalPreviewAccess />);
  expect(await screen.findByRole("alert")).toHaveTextContent("Super admin autorizada");
});
