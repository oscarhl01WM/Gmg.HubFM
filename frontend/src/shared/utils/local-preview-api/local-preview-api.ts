export type LocalPreviewReport = {
  isComplete: boolean;
  environment: string;
  pipelineId: string;
  total: number;
  archived: number;
  active: number;
  historical: number;
  unknownState: number;
  noContact: number;
  oneContact: number;
  multipleContacts: number;
  activeConflicts: number | null;
  failure: string | null;
  failureStage: string | null;
  failureArchived: boolean | null;
};

export class LocalPreviewError extends Error {}

export async function runLocalPreview(): Promise<LocalPreviewReport> {
  const base = process.env.NEXT_PUBLIC_HUB_API_URL || "https://localhost:7200";
  let url: URL;
  try {
    url = new URL(base);
    if (
      !["http:", "https:"].includes(url.protocol) ||
      !["localhost", "127.0.0.1", "[::1]"].includes(url.hostname) ||
      url.username ||
      url.password
    )
      throw new Error();
  } catch {
    throw new LocalPreviewError("La dirección de la API local no es válida.");
  }

  let response: Response;
  try {
    response = await fetch(
      new URL("/api/v1/development/hubspot-preview", url),
      {
        method: "POST",
        headers: { "X-Hub-Local-Preview": "1" },
        credentials: "include",
        cache: "no-store",
      },
    );
  } catch {
    throw new LocalPreviewError("No fue posible conectar con la API local.");
  }
  if (response.status === 409)
    throw new LocalPreviewError(
      "Ya hay una lectura en curso. Inténtalo de nuevo en unos momentos.",
    );
  if (response.status === 401 || response.status === 403)
    throw new LocalPreviewError("Inicia sesión con una cuenta Super admin autorizada.");
  if (!response.ok)
    throw new LocalPreviewError(
      "La lectura local no está disponible. Verifica que la API y el worker estén configurados.",
    );

  try {
    const value: unknown = await response.json();
    if (!isReport(value)) throw new Error();
    return value;
  } catch {
    throw new LocalPreviewError(
      "La API devolvió un resultado de lectura inválido.",
    );
  }
}

function isReport(value: unknown): value is LocalPreviewReport {
  if (!value || typeof value !== "object") return false;
  const data = value as Record<string, unknown>;
  const counts = [
    "total",
    "archived",
    "active",
    "historical",
    "unknownState",
    "noContact",
    "oneContact",
    "multipleContacts",
  ];
  return (
    typeof data.isComplete === "boolean" &&
    data.environment === "Development" &&
    typeof data.pipelineId === "string" &&
    data.pipelineId.length > 0 &&
    counts.every(
      (key) => Number.isSafeInteger(data[key]) && (data[key] as number) >= 0,
    ) &&
    (data.activeConflicts === null ||
      (Number.isSafeInteger(data.activeConflicts) &&
        (data.activeConflicts as number) >= 0)) &&
    (data.failure === null || typeof data.failure === "string") &&
    (data.failureStage === null || typeof data.failureStage === "string") &&
    (data.failureArchived === null || typeof data.failureArchived === "boolean")
  );
}
