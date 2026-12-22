import type {
  SynchronizationClient,
  SynchronizationExecution,
} from "./synchronization-panel";

type ApiRequest = (path: string, method: "GET" | "POST") => Promise<unknown>;

const path = "/api/v1/student-synchronizations";
const statuses = new Set([
  "pending",
  "running",
  "completed",
  "partial",
  "failed",
]);

function invalidResponse(): never {
  throw new Error("Respuesta de sincronización no válida.");
}

function parseResponse(value: unknown): SynchronizationExecution {
  if (!value || typeof value !== "object") return invalidResponse();
  const item = value as Record<string, unknown>;
  if (
    typeof item.executionId !== "string" ||
    !item.executionId.trim() ||
    typeof item.status !== "string" ||
    !statuses.has(item.status)
  )
    return invalidResponse();

  const result: SynchronizationExecution = {
    executionId: item.executionId,
    status: item.status as SynchronizationExecution["status"],
  };
  if (item.counts !== undefined) {
    if (!item.counts || typeof item.counts !== "object")
      return invalidResponse();
    const counts = item.counts as Record<string, unknown>;
    const names = ["created", "contactUpdated", "unchanged", "failed"] as const;
    if (
      !names.every(
        (name) =>
          Number.isSafeInteger(counts[name]) && (counts[name] as number) >= 0,
      )
    ) {
      return invalidResponse();
    }
    result.counts = {
      created: counts.created as number,
      contactUpdated: counts.contactUpdated as number,
      unchanged: counts.unchanged as number,
      failed: counts.failed as number,
    };
  }
  return result;
}

// El transporte y la sesión deben ser provistos por la integración aprobada del Hub.
export function createSynchronizationClient(
  request: ApiRequest,
): SynchronizationClient {
  return {
    async start() {
      return parseResponse(await request(path, "POST"));
    },
    async get(executionId) {
      if (!executionId.trim()) return invalidResponse();
      const result = parseResponse(
        await request(`${path}/${encodeURIComponent(executionId)}`, "GET"),
      );
      if (result.executionId !== executionId) return invalidResponse();
      return result;
    },
    async latest() {
      const result = await request(`${path}/latest`, "GET");
      return result === null ? null : parseResponse(result);
    },
  };
}
