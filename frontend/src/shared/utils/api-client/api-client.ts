const apiBase = process.env.NEXT_PUBLIC_HUB_API_URL ?? "";

export async function apiRequest(path: string, init: RequestInit = {}): Promise<Response> {
  return fetch(`${apiBase}${path}`, {
    ...init,
    credentials: "include",
    cache: "no-store",
    headers: { "Content-Type": "application/json", ...init.headers },
  });
}
