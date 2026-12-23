import { apiRequest } from "@/shared/utils/api-client/api-client";

export type StudentStatus = "Activo" | "Egresado" | "Excluido" | "Retiro voluntario";
export type Student = {
  id: string;
  name: string | null;
  identification: string | null;
  specialty: string | null;
  coordination: string | null;
};
export type StudentProfile = Student & { email: string | null; phone: string | null };
export type StudentFilters = Record<string, string>;
export type StudentPage = {
  items: Student[];
  page: number;
  totalPages: number;
  total: number;
  coordinationOptions: string[];
  selectedCoordination: string | null;
};

async function readResponse<T>(response: Response): Promise<T> {
  if (response.status === 401 || response.status === 403) throw new Error("Inicia sesión con una cuenta autorizada para consultar estudiantes.");
  if (response.status === 404) throw new Error("No se encontró el estudiante solicitado.");
  if (!response.ok) throw new Error("No fue posible consultar la información de estudiantes. Inténtalo de nuevo.");
  return response.json() as Promise<T>;
}

export async function getStudents(
  state: StudentStatus,
  page: number,
  filters?: StudentFilters,
  coordination?: string,
): Promise<StudentPage> {
  const query = new URLSearchParams({ state, page: String(page) });
  for (const [column, value] of Object.entries(filters ?? {})) {
    if (value.trim()) query.set(`filters[${column}]`, value.trim());
  }
  if (coordination?.trim()) query.set("coordination", coordination.trim());
  return readResponse<StudentPage>(await apiRequest(`/api/v1/students?${query}`));
}

export async function getStudent(id: string): Promise<StudentProfile> {
  return readResponse<StudentProfile>(await apiRequest(`/api/v1/students/${encodeURIComponent(id)}/profile`));
}

export function displayStudentValue(value: string | null | undefined): string {
  return value?.trim() || "No disponible";
}
