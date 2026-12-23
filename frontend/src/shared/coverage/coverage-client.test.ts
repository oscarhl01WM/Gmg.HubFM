import { createCoverageClient, CoverageApiError } from "./coverage-client";

function response(status: number, payload: unknown): Response {
  return { ok: status >= 200 && status < 300, status, json: async () => payload } as unknown as Response;
}

describe("coverage client", () => {
  it("requests a page and retains its filtered total", async () => {
    const request = jest.fn().mockResolvedValue(response(200, { items: [], page: 2, pageSize: 10, totalCount: 11 }));
    const client = createCoverageClient(request);
    expect(await client.list("owned", 2, 10)).toEqual({ items: [], page: 2, pageSize: 10, totalCount: 11 });
    expect(request).toHaveBeenCalledWith("/api/v1/coverages?view=owned&page=2&pageSize=10", expect.objectContaining({ method: "GET" }));
  });

  it("sends calendar dates unchanged", async () => {
    const request = jest.fn().mockResolvedValue(response(201, { id: "coverage" }));
    const client = createCoverageClient(request);
    await client.create({ coveredAccountId: "owner", delegateAccountId: "delegate", startDate: "2026-12-24", endDate: "2026-12-25" });
    expect(request).toHaveBeenCalledWith("/api/v1/coverages", expect.objectContaining({
      method: "POST", body: JSON.stringify({ coveredAccountId: "owner", delegateAccountId: "delegate", startDate: "2026-12-24", endDate: "2026-12-25" }),
    }));
  });

  it("reports a conflict without repeating the mutation", async () => {
    const request = jest.fn().mockResolvedValue(response(409, { message: "Cambio simultáneo" }));
    const client = createCoverageClient(request);
    await expect(client.changeDates("coverage", { startDate: "2026-12-24", endDate: "2026-12-25", version: "old" })).rejects.toMatchObject({ status: 409 } satisfies Partial<CoverageApiError>);
    expect(request).toHaveBeenCalledTimes(1);
  });
  it("uses the shared client with credentials", async () => {
    const original = global.fetch;
    global.fetch = jest.fn().mockResolvedValue(response(200, { items: [], page: 1, pageSize: 50, totalCount: 0 }));
    try {
      await createCoverageClient().list("received", 1, 50);
      expect(global.fetch).toHaveBeenCalledWith(expect.stringContaining("/api/v1/coverages?view=received"),
        expect.objectContaining({ credentials: "include", cache: "no-store" }));
    } finally {
      global.fetch = original;
    }
  });
  it("loads a coverage with an encoded identifier", async () => {
    const request = jest.fn().mockResolvedValue(response(200, { id: "a/b" }));
    expect(await createCoverageClient(request).get("a/b")).toEqual({ id: "a/b" });
    expect(request).toHaveBeenCalledWith("/api/v1/coverages/a%2Fb", { method: "GET" });
  });

  it("loads history and candidates with paginated queries", async () => {
    const page = { items: [], page: 1, pageSize: 50, totalCount: 0 };
    const request = jest.fn().mockResolvedValue(response(200, page));
    const client = createCoverageClient(request);
    expect(await client.history("item")).toEqual(page);
    expect(await client.candidates("delegate", "owner")).toEqual(page);
    expect(request).toHaveBeenNthCalledWith(1, "/api/v1/coverages/item/history?page=1&pageSize=50", { method: "GET" });
    expect(request).toHaveBeenNthCalledWith(2, "/api/v1/coverages/candidates?purpose=delegate&page=1&pageSize=50&coveredAccountId=owner", { method: "GET" });
  });

  it("sends revocation with its version", async () => {
    const request = jest.fn().mockResolvedValue(response(200, { id: "item" }));
    await createCoverageClient(request).revoke("item", "version");
    expect(request).toHaveBeenCalledWith("/api/v1/coverages/item/revocations", { method: "POST", body: JSON.stringify({ version: "version" }) });
  });

  it("rejects malformed pagination", async () => {
    const request = jest.fn().mockResolvedValue(response(200, { items: [], page: 0, pageSize: 50, totalCount: -1 }));
    await expect(createCoverageClient(request).list("owned")).rejects.toThrow("La respuesta de coberturas no es válida.");
  });

  it("uses a generic message when an error has no readable body", async () => {
    const bad = { ok: false, status: 500, json: async () => { throw new Error("invalid json"); } } as unknown as Response;
    await expect(createCoverageClient(jest.fn().mockResolvedValue(bad)).get("item")).rejects.toMatchObject({ status: 500, message: "No se pudo completar la operación." });
  });
  it("allows the server to derive the portfolio from a coordination session", async () => {
    const request = jest.fn().mockResolvedValue(response(201, { id: "coverage" }));
    const data = { delegateAccountId: "delegate", startDate: "2026-12-24", endDate: "2026-12-25" };
    await createCoverageClient(request).create(data);
    expect(request).toHaveBeenCalledWith("/api/v1/coverages", expect.objectContaining({ body: JSON.stringify(data) }));
  });
});
