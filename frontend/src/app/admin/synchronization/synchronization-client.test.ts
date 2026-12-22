import { createSynchronizationClient } from "./synchronization-client";

describe("synchronization client", () => {
  it("starts only through the Hub API contract", async () => {
    const request = jest
      .fn()
      .mockResolvedValue({ executionId: "run", status: "pending" });
    const result = await createSynchronizationClient(request).start();
    expect(request).toHaveBeenCalledWith(
      "/api/v1/student-synchronizations",
      "POST",
    );
    expect(result).toEqual({ executionId: "run", status: "pending" });
  });

  it("encodes the execution id and reads its status", async () => {
    const request = jest.fn().mockResolvedValue({
      executionId: "a/b",
      status: "completed",
      counts: {
        created: 1,
        contactUpdated: 0,
        unchanged: 2,
        failed: 0,
      },
    });
    const result = await createSynchronizationClient(request).get("a/b");
    expect(request).toHaveBeenCalledWith(
      "/api/v1/student-synchronizations/a%2Fb",
      "GET",
    );
    expect(result.counts?.unchanged).toBe(2);
  });

  it("loads the latest execution when returning to the page", async () => {
    const request = jest.fn().mockResolvedValue({ executionId: "run", status: "running" });
    expect(await createSynchronizationClient(request).latest!()).toEqual({ executionId: "run", status: "running" });
    expect(request).toHaveBeenCalledWith("/api/v1/student-synchronizations/latest", "GET");
  });

  it("handles an empty execution history", async () => {
    const client = createSynchronizationClient(jest.fn().mockResolvedValue(null));
    expect(await client.latest!()).toBeNull();
  });

  it.each([
    null,
    { executionId: "run", status: "unexpected" },
    {
      executionId: "run",
      status: "completed",
      counts: { created: -1, contactUpdated: 0, unchanged: 0, failed: 0 },
    },
  ])("rejects an invalid response", async (response) => {
    const client = createSynchronizationClient(
      jest.fn().mockResolvedValue(response),
    );
    await expect(client.start()).rejects.toThrow(
      "Respuesta de sincronización no válida.",
    );
  });

  it("rejects responses for another execution", async () => {
    const client = createSynchronizationClient(
      jest.fn().mockResolvedValue({ executionId: "other", status: "running" }),
    );
    await expect(client.get("run")).rejects.toThrow(
      "Respuesta de sincronización no válida.",
    );
  });
});
