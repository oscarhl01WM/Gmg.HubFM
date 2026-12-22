import { apiRequest } from "./api-client";
import { getStudent, getStudents } from "./students-api";

jest.mock("./api-client", () => ({ apiRequest: jest.fn() }));
afterEach(() => jest.resetAllMocks());

it("consulta el estado seleccionado a través de la API del Hub", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ items: [] }) } as Response);
  await getStudents("Retiro voluntario", 2);
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/students?state=Retiro+voluntario&page=2");
});

it("informa falta de autorización sin revelar el error del servidor", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: false, status: 403 } as Response);
  await expect(getStudent("id")).rejects.toThrow("cuenta autorizada");
});

it("consulta el perfil por el identificador local", async () => {
  jest.mocked(apiRequest).mockResolvedValue({ ok: true, json: async () => ({ id: "student-1" }) } as Response);
  await getStudent("student-1");
  expect(apiRequest).toHaveBeenCalledWith("/api/v1/students/student-1/profile");
});
