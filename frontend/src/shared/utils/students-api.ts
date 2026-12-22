import { apiRequest } from "@/shared/utils/api-client";

export type StudentStatus = "Activo" | "Egresado" | "Excluido" | "Retiro voluntario";
export type Student = {
  id: string;
  name: string | null;
  identification: string | null;
  specialty: string | null;
  coordination: string | null;
};
export type StudentPage = { items: Student[]; page: number; totalPages: number; total: number };

async function readResponse<T>(response: Response): Promise<T> {
  if (response.status === 401 || response.status === 403) throw new Error("Inicia sesión con una cuenta autorizada para consultar estudiantes.");
  if (response.status === 404) throw new Error("No se encontró el estudiante solicitado.");
  if (!response.ok) throw new Error("No fue posible consultar la información de estudiantes. Inténtalo de nuevo.");
  return response.json() as Promise<T>;
}

export async function getStudents(state: StudentStatus, page: number): Promise<StudentPage> {
  const query = new URLSearchParams({ state, page: String(page) });
  return readResponse<StudentPage>(await apiRequest(`/api/v1/students?${query}`));
}

export async function getStudent(id: string): Promise<Student> {
  return readResponse<Student>(await apiRequest(`/api/v1/students/${encodeURIComponent(id)}/profile`));
}

export function displayStudentValue(value: string | null | undefined): string {
  return value?.trim() || "No disponible";
}
