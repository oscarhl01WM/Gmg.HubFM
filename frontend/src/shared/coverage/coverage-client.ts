import { apiRequest } from "@/shared/utils/api-client/api-client";

export type CoverageView = "owned" | "received" | "all";
export type CoverageStatus = "Scheduled" | "Active" | "Expired" | "Revoked";

export interface CoveragePerson {
  id: string;
  label: string;
}

export interface Coverage {
  id: string;
  covered: CoveragePerson;
  delegate: CoveragePerson;
  createdBy: CoveragePerson;
  startDate: string;
  endDate: string;
  createdAtUtc: string;
  temporalStatus: CoverageStatus;
  suspended: boolean;
  version?: string;
}

export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CoverageHistory {
  id: string;
  action: string;
  occurredAtUtc: string;
  actor: CoveragePerson;
  previousStartDate: string | null;
  previousEndDate: string | null;
  newStartDate: string;
  newEndDate: string;
  securityEventId: string;
}

export interface CreateCoverage {
  coveredAccountId?: string;
  delegateAccountId: string;
  startDate: string;
  endDate: string;
}

export interface UpdateCoverageDates {
  startDate: string;
  endDate: string;
  version: string;
}

export class CoverageApiError extends Error {
  constructor(public readonly status: number, message: string) {
    super(message);
    this.name = "CoverageApiError";
  }
}

type Request = (path: string, init?: RequestInit) => Promise<Response>;

async function readResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null) as { message?: unknown } | null;
    const message = typeof body?.message === "string" ? body.message : "No se pudo completar la operación.";
    throw new CoverageApiError(response.status, message);
  }
  return await response.json() as T;
}

export function createCoverageClient(request: Request = apiRequest) {
  const getPage = async <T>(path: string): Promise<Page<T>> => {
    const result = await readResponse<Page<T>>(await request(path, { method: "GET" }));
    if (!Array.isArray(result?.items) || !Number.isInteger(result.page) || !Number.isInteger(result.pageSize)
      || !Number.isInteger(result.totalCount) || result.page < 1 || result.pageSize < 1 || result.totalCount < 0) {
      throw new CoverageApiError(0, "La respuesta de coberturas no es válida.");
    }
    return result;
  };
  return {
    list(view: CoverageView, page = 1, pageSize = 50): Promise<Page<Coverage>> {
      return getPage(`/api/v1/coverages?view=${view}&page=${page}&pageSize=${pageSize}`);
    },
    get(id: string): Promise<Coverage> {
      return request(`/api/v1/coverages/${encodeURIComponent(id)}`, { method: "GET" }).then(readResponse<Coverage>);
    },
    history(id: string, page = 1, pageSize = 50): Promise<Page<CoverageHistory>> {
      return getPage(`/api/v1/coverages/${encodeURIComponent(id)}/history?page=${page}&pageSize=${pageSize}`);
    },
    candidates(purpose: "owner" | "delegate", coveredAccountId?: string, page = 1, pageSize = 50): Promise<Page<CoveragePerson>> {
      const params = new URLSearchParams({ purpose, page: String(page), pageSize: String(pageSize) });
      if (coveredAccountId) params.set("coveredAccountId", coveredAccountId);
      return getPage(`/api/v1/coverages/candidates?${params}`);
    },
    create(data: CreateCoverage): Promise<Coverage> {
      return request("/api/v1/coverages", { method: "POST", body: JSON.stringify(data) }).then(readResponse<Coverage>);
    },
    changeDates(id: string, data: UpdateCoverageDates): Promise<Coverage> {
      return request(`/api/v1/coverages/${encodeURIComponent(id)}/dates`, { method: "PATCH", body: JSON.stringify(data) }).then(readResponse<Coverage>);
    },
    revoke(id: string, version: string): Promise<Coverage> {
      return request(`/api/v1/coverages/${encodeURIComponent(id)}/revocations`, { method: "POST", body: JSON.stringify({ version }) }).then(readResponse<Coverage>);
    },
  };
}
