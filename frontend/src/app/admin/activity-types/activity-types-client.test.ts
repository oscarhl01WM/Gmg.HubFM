import { apiRequest } from "@/shared/utils/api-client/api-client";
import { createActivityType, getActivityType, listActivityTypes, lookupActivityProperty } from "./activity-types-client";

jest.mock("@/shared/utils/api-client/api-client", () => ({ apiRequest: jest.fn() }));

function response(status: number, body: unknown): Response {
  return { ok: status >= 200 && status < 300, status, json: async () => body } as Response;
}

beforeEach(() => jest.resetAllMocks());

it("busca metadatos mediante la API del Hub y codifica el nombre", async () => {
  const property = { internalName: "a/b", name: "Nombre", propertyType: "text" };
  jest.mocked(apiRequest).mockResolvedValue(response(200, property));
  await expect(lookupActivityProperty("a/b")).resolves.toEqual(property);
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/activity-types/hubspot-properties/a%2Fb");
});

it("envía la obligatoriedad opcional y las referencias de propiedades al crear", async () => {
  const request = { internalName: "principal", specialProperties: [
    { isLocal: true as const, name: "Nota", propertyType: "text" as const, isRequiredForCompletion: false },
    { isLocal: false as const, internalName: "centro", isRequiredForCompletion: true },
  ] };
  jest.mocked(apiRequest).mockResolvedValue(response(201, { id: "tipo" }));
  await createActivityType(request);
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/activity-types", { method: "POST", body: JSON.stringify(request) });
});

it("lista y consulta por identificador codificado", async () => {
  jest.mocked(apiRequest).mockResolvedValueOnce(response(200, [])).mockResolvedValueOnce(response(200, { id: "a/b" }));
  await expect(listActivityTypes()).resolves.toEqual([]);
  await getActivityType("a/b");
  expect(apiRequest).toHaveBeenNthCalledWith(2, "/api/v1/activity-types/a%2Fb");
});

it.each([
  [401, "Inicia sesión con una cuenta Super admin."],
  [403, "Inicia sesión con una cuenta Super admin."],
  [404, "No se encontró la propiedad solicitada."],
  [422, "El tipo de propiedad no está soportado."],
  [503, "No se pudo consultar HubSpot. Inténtalo de nuevo."],
])("distingue el error de búsqueda %i", async (status, message) => {
  jest.mocked(apiRequest).mockResolvedValue(response(status, {}));
  await expect(lookupActivityProperty("nombre")).rejects.toThrow(message);
});

it("informa un conflicto al crear", async () => {
  jest.mocked(apiRequest).mockResolvedValue(response(409, {}));
  await expect(createActivityType({ internalName: "principal", specialProperties: [] }))
    .rejects.toThrow("El tipo o alguna propiedad ya está en uso.");
});
