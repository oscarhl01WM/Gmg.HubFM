type ApiRequest = (path: string, method: "POST") => Promise<unknown>;

export type ActivityTypeSynchronizationStatus = "completed" | "partial" | "failed" | "empty";

export interface ActivityTypeSynchronizationError {
  internalName: string;
  code: string;
  message: string;
}

export interface ActivityTypeSynchronizationResult {
  status: ActivityTypeSynchronizationStatus;
  total: number;
  updated: number;
  unchanged: number;
  failed: number;
  errors: ActivityTypeSynchronizationError[];
}

function invalidResponse(): never {
  throw new Error("Respuesta de sincronización de tipos no válida.");
}

function parseResult(value: unknown): ActivityTypeSynchronizationResult {
  if (!value || typeof value !== "object") return invalidResponse();
  const item = value as Record<string, unknown>;
  const counts = [item.total, item.updated, item.unchanged, item.failed];
  if (!counts.every(count => Number.isSafeInteger(count) && (count as number) >= 0)) return invalidResponse();
  const [total, updated, unchanged, failed] = counts as number[];
  if (total !== updated + unchanged + failed || !Array.isArray(item.errors) || item.errors.length !== failed)
    return invalidResponse();
  const errors: ActivityTypeSynchronizationError[] = item.errors.map((error: unknown) => {
    if (!error || typeof error !== "object") return invalidResponse();
    const entry = error as Record<string, unknown>;
    if (typeof entry.internalName !== "string" || !entry.internalName.trim() ||
        typeof entry.code !== "string" || !entry.code.trim() ||
        typeof entry.message !== "string" || !entry.message.trim()) return invalidResponse();
    return { internalName: entry.internalName, code: entry.code, message: entry.message };
  });
  const expected = total === 0 ? "empty" : failed === 0 ? "completed" :
    failed === total ? "failed" : "partial";
  if (item.status !== expected) return invalidResponse();
  return { status: expected, total, updated, unchanged, failed, errors };
}

/** Sincroniza únicamente el catálogo de tipos mediante la API autenticada del Hub. */
export function createActivityTypeSynchronizationClient(request: ApiRequest) {
  return {
    async start(): Promise<ActivityTypeSynchronizationResult> {
      return parseResult(await request("/api/v1/activity-type-synchronizations", "POST"));
    },
  };
}
