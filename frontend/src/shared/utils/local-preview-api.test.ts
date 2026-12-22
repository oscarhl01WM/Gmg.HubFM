import { runLocalPreview } from "./local-preview-api";

const report = {
  isComplete: true,
  environment: "Development",
  pipelineId: "default",
  total: 2,
  archived: 0,
  active: 1,
  historical: 1,
  unknownState: 0,
  noContact: 0,
  oneContact: 2,
  multipleContacts: 0,
  activeConflicts: 0,
  failure: null,
  failureStage: null,
  failureArchived: null,
};

beforeEach(() => {
  global.fetch = jest.fn();
});
afterEach(() => jest.restoreAllMocks());

it("requests the local preview with the authenticated session", async () => {
  const fetchMock = jest
    .spyOn(global, "fetch")
    .mockResolvedValue({ ok: true, json: async () => report } as Response);
  expect(await runLocalPreview()).toEqual(report);
  expect(fetchMock).toHaveBeenCalledWith(
    new URL("https://localhost:7200/api/v1/development/hubspot-preview"),
    expect.objectContaining({
      method: "POST",
      credentials: "include",
      headers: { "X-Hub-Local-Preview": "1" },
    }),
  );
});

it("reports an unauthorized session", async () => {
  jest.spyOn(global, "fetch").mockResolvedValue({ ok: false, status: 403 } as Response);
  await expect(runLocalPreview()).rejects.toThrow("Super admin autorizada");
});

it("shows a safe message when a preview is already running", async () => {
  jest
    .spyOn(global, "fetch")
    .mockResolvedValue({ ok: false, status: 409 } as Response);
  await expect(runLocalPreview()).rejects.toThrow(
    "Ya hay una lectura en curso",
  );
});

it("rejects invalid responses and hides internal errors", async () => {
  jest
    .spyOn(global, "fetch")
    .mockResolvedValue({
      ok: true,
      json: async () => ({ ...report, total: -1 }),
    } as Response);
  await expect(runLocalPreview()).rejects.toThrow(
    "resultado de lectura inválido",
  );
});
