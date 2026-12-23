import { apiRequest } from "@/shared/utils/api-client/api-client";

export type ActivityPropertyType = "multiSelect" | "select" | "text" | "textarea" | "phoneNumber";
export type ActivityOption = { value: string; label: string; hidden: boolean };
export type ActivityPropertyMetadata = {
  internalName: string;
  name: string;
  propertyType: ActivityPropertyType;
  options?: ActivityOption[];
};
export type ActivityTypeSummary = {
  id: string;
  name: string;
  internalName: string;
  propertyType: ActivityPropertyType;
};
export type ActivitySpecialProperty = {
  id: string;
  name: string;
  propertyType: ActivityPropertyType;
  isLocal: boolean;
  isRequiredForCompletion: boolean;
  internalName?: string | null;
  options?: ActivityOption[] | null;
};
export type ActivityType = ActivityTypeSummary & { specialProperties: ActivitySpecialProperty[] };
export type NewSpecialProperty =
  | { isLocal: true; name: string; propertyType: "text" | "textarea"; isRequiredForCompletion: boolean }
  | { isLocal: false; internalName: string; isRequiredForCompletion: boolean };
export type NewActivityType = { internalName: string; specialProperties: NewSpecialProperty[] };

type Operation = "lookup" | "create" | "read";
const path = "/api/v1/activity-types";

async function readResponse<T>(response: Response, operation: Operation): Promise<T> {
  if (response.status === 401 || response.status === 403)
    throw new Error("Inicia sesión con una cuenta Super admin.");
  if (response.status === 404)
    throw new Error(operation === "lookup" || operation === "create"
      ? "No se encontró la propiedad solicitada." : "No se encontró el tipo solicitado.");
  if (response.status === 409) throw new Error("El tipo o alguna propiedad ya está en uso.");
  if (response.status === 422) throw new Error("El tipo de propiedad no está soportado.");
  if (response.status === 502 || response.status === 503)
    throw new Error("No se pudo consultar HubSpot. Inténtalo de nuevo.");
  if (!response.ok) throw new Error("No fue posible procesar la solicitud. Revisa los datos e inténtalo de nuevo.");
  return response.json() as Promise<T>;
}

export async function lookupActivityProperty(internalName: string): Promise<ActivityPropertyMetadata> {
  return readResponse(await apiRequest(`${path}/hubspot-properties/${encodeURIComponent(internalName)}`), "lookup");
}

export async function createActivityType(request: NewActivityType): Promise<ActivityType> {
  return readResponse(await apiRequest(path, { method: "POST", body: JSON.stringify(request) }), "create");
}

export async function listActivityTypes(): Promise<ActivityTypeSummary[]> {
  return readResponse(await apiRequest(path), "read");
}

export async function getActivityType(id: string): Promise<ActivityType> {
  return readResponse(await apiRequest(`${path}/${encodeURIComponent(id)}`), "read");
}
