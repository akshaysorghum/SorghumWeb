const serverBase = process.env.API_URL ?? "http://localhost:8080";
const publicBase = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:8080";

export class ApiError extends Error {
  constructor(public readonly status: number, message: string) { super(message); }
}

export async function serverGet<T>(path: string): Promise<T> {
  const response = await fetch(`${serverBase}${path}`, { cache: "no-store" });
  if (!response.ok) throw new ApiError(response.status, `Content service returned ${response.status} for ${path}`);
  return response.json() as Promise<T>;
}

export async function adminRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const response = await fetch(`${publicBase}${path}`, {
    ...init,
    credentials: "include",
    headers: { ...(init.body instanceof FormData ? {} : { "Content-Type": "application/json" }), ...init.headers },
  });
  if (response.status === 401) {
    if (typeof window !== "undefined") window.location.assign("/admin/login");
    throw new Error("Please sign in again.");
  }
  if (!response.ok) {
    const body = await response.json().catch(() => null);
    throw new Error(body?.detail ?? body?.message ?? body?.title ?? `Request failed (${response.status}).`);
  }
  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

export { publicBase };
export function assetUrl(path?: string) {
  if (!path) return "";
  return /^https?:\/\//i.test(path) ? path : `${publicBase}${path.startsWith("/") ? "" : "/"}${path}`;
}
