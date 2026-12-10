import type { CompareResult, ExoplanetDetail, ExoplanetListItem, PagedResult, ValidationProblem } from "./types";

const REFERENCE_NAMES: Record<string, string> = { earth: "Terra", jupiter: "Júpiter" };
// Empty = same origin (Vite proxy in dev). In production, the API URL; a bare host (as Render's
// fromService gives it, e.g. "exoatlas-api.onrender.com") gets https:// in front.
const BASE = normalizeBase(import.meta.env.VITE_API_BASE as string | undefined);

/** True when the API lives on another host (production build), false with the dev proxy. */
export const apiIsRemote = BASE !== "";

function normalizeBase(raw: string | undefined): string {
  const v = (raw ?? "").trim().replace(/\/+$/, "");
  if (!v) return "";
  return /^https?:\/\//i.test(v) ? v : `https://${v}`;
}

export class ApiError extends Error {
  constructor(public status: number, public problem: ValidationProblem | null) {
    super(describe(status, problem));
  }
}

function describe(status: number, p: ValidationProblem | null): string {
  if (p?.errors) return Object.values(p.errors).flat().join(" ");
  if (p?.detail) return p.detail;
  if (p?.title) return p.title;
  if (status === 0) return "Não foi possível falar com a API do ExoAtlas.";
  return `A API respondeu ${status}.`;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(BASE + path, { ...init, headers: { Accept: "application/json", ...(init?.body ? { "Content-Type": "application/json" } : {}) } });
  } catch {
    throw new ApiError(0, null);
  }
  if (!res.ok) {
    let problem: ValidationProblem | null = null;
    try { problem = await res.json(); } catch { /* not JSON */ }
    throw new ApiError(res.status, problem);
  }
  return res.json() as Promise<T>;
}

export const api = {
  search: (params: URLSearchParams, signal?: AbortSignal) =>
    request<PagedResult<ExoplanetListItem>>(`/api/v1/exoplanets?${params}`, { signal }),
  get: (id: number, signal?: AbortSignal) => request<ExoplanetDetail>(`/api/v1/exoplanets/${id}`, { signal }),
  compare: async (ids: number[], includeEarth: boolean, includeJupiter: boolean, signal?: AbortSignal) => {
    const r = await request<CompareResult>(`/api/v1/exoplanets/compare`, {
      method: "POST",
      body: JSON.stringify({ ids, includeEarth, includeJupiter }),
      signal,
    });
    return { ...r, bodies: r.bodies.map((b) => ({ ...b, name: REFERENCE_NAMES[b.id] ?? b.name })) };
  },
};
