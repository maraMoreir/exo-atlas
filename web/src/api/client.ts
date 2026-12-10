import type { CompareResult, ExoplanetDetail, ExoplanetListItem, PagedResult, ValidationProblem } from "./types";

const REFERENCE_NAMES: Record<string, string> = { earth: "Terra", jupiter: "Júpiter" };
const BASE_URL = normalizeBaseUrl(import.meta.env.VITE_API_BASE as string | undefined);

/** True when the API lives on another host (production build), false with the dev proxy. */
export const apiIsRemote = BASE_URL !== "";

function normalizeBaseUrl(rawUrl: string | undefined): string {
  const trimmed = (rawUrl ?? "").trim().replace(/\/+$/, "");
  if (!trimmed) return "";
  if (/^https?:\/\//i.test(trimmed)) return trimmed;
  return trimmed.includes(".") ? `https://${trimmed}` : `https://${trimmed}.onrender.com`;
}

export class ApiError extends Error {
  constructor(public status: number, public problem: ValidationProblem | null) {
    super(describeError(status, problem));
  }
}

function describeError(status: number, problem: ValidationProblem | null): string {
  if (problem?.errors) return Object.values(problem.errors).flat().join(" ");
  if (problem?.detail) return problem.detail;
  if (problem?.title) return problem.title;
  if (status === 0) return "Não foi possível falar com a API do ExoAtlas.";
  return `A API respondeu ${status}.`;
}

async function readProblem(response: Response): Promise<ValidationProblem | null> {
  try {
    return await response.json();
  } catch {
    return null;
  }
}

async function request<TResponse>(path: string, init?: RequestInit): Promise<TResponse> {
  const headers = { Accept: "application/json", ...(init?.body ? { "Content-Type": "application/json" } : {}) };
  let response: Response;
  try {
    response = await fetch(BASE_URL + path, { ...init, headers });
  } catch {
    throw new ApiError(0, null);
  }
  if (!response.ok) throw new ApiError(response.status, await readProblem(response));
  return response.json() as Promise<TResponse>;
}

export const api = {
  search: (params: URLSearchParams, signal?: AbortSignal) =>
    request<PagedResult<ExoplanetListItem>>(`/api/v1/exoplanets?${params}`, { signal }),
  get: (id: number, signal?: AbortSignal) => request<ExoplanetDetail>(`/api/v1/exoplanets/${id}`, { signal }),
  compare: async (ids: number[], includeEarth: boolean, includeJupiter: boolean, signal?: AbortSignal) => {
    const result = await request<CompareResult>(`/api/v1/exoplanets/compare`, {
      method: "POST",
      body: JSON.stringify({ ids, includeEarth, includeJupiter }),
      signal,
    });
    const bodies = result.bodies.map((body) => ({ ...body, name: REFERENCE_NAMES[body.id] ?? body.name }));
    return { ...result, bodies };
  },
};
