import { createActivityTypeSynchronizationClient } from "./activity-type-synchronization-client";

describe("activity type synchronization client", () => {
  it("starts only the activity type synchronization and returns the partial result", async () => {
    const result = {
      status: "partial", total: 3, updated: 1, unchanged: 1, failed: 1,
      errors: [{ internalName: "nivel", code: "unavailable", message: "No se pudo consultar." }],
    };
    const request = jest.fn().mockResolvedValue(result);
    expect(await createActivityTypeSynchronizationClient(request).start()).toEqual(result);
    expect(request).toHaveBeenCalledWith("/api/v1/activity-type-synchronizations", "POST");
  });

  it.each([
    { status: "completed", total: 1, updated: 0, unchanged: 1, failed: 0, errors: [] },
    { status: "empty", total: 0, updated: 0, unchanged: 0, failed: 0, errors: [] },
    { status: "failed", total: 1, updated: 0, unchanged: 0, failed: 1,
      errors: [{ internalName: "nivel", code: "failed", message: "Error" }] },
  ])("accepts valid status $status", async (result) => {
    expect(await createActivityTypeSynchronizationClient(jest.fn().mockResolvedValue(result)).start()).toEqual(result);
  });

  it.each([
    null,
    { status: "unknown", total: 0, updated: 0, unchanged: 0, failed: 0, errors: [] },
    { status: "completed", total: 1, updated: -1, unchanged: 2, failed: 0, errors: [] },
    { status: "completed", total: 2, updated: 1, unchanged: 0, failed: 0, errors: [] },
    { status: "partial", total: 1, updated: 0, unchanged: 0, failed: 1, errors: [] },
    { status: "empty", total: 1, updated: 1, unchanged: 0, failed: 0, errors: [] },
  ])("rejects an inconsistent response", async (result) => {
    await expect(createActivityTypeSynchronizationClient(jest.fn().mockResolvedValue(result)).start())
      .rejects.toThrow("Respuesta de sincronización de tipos no válida.");
  });

  it("propagates transport errors", async () => {
    await expect(createActivityTypeSynchronizationClient(jest.fn().mockRejectedValue(new Error("Sin conexión"))).start())
      .rejects.toThrow("Sin conexión");
  });
});
