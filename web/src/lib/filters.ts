import type { HabitabilityClass } from "../api/types";

export interface RangeDef { key: string; label: string; unit: string; min: string; max: string; step?: number; hint?: string }

/** Range filters exposed by GET /api/v1/exoplanets (minX and maxX pairs). */
export const RANGES: RangeDef[] = [
  { key: "radius", label: "Raio", unit: "R⊕", min: "minRadius", max: "maxRadius", step: 0.1, hint: "Terra = 1" },
  { key: "mass", label: "Massa", unit: "M⊕", min: "minMass", max: "maxMass", step: 0.1, hint: "Terra = 1" },
  { key: "temp", label: "Temperatura de equilíbrio", unit: "K", min: "minTemp", max: "maxTemp", step: 10, hint: "Terra ≈ 255 K" },
  { key: "period", label: "Período orbital", unit: "dias", min: "minPeriod", max: "maxPeriod", step: 1 },
  { key: "distance", label: "Distância da Terra", unit: "anos-luz", min: "minDistance", max: "maxDistance", step: 1 },
  { key: "hab", label: "Índice de habitabilidade", unit: "0–100", min: "minHabitability", max: "maxHabitability", step: 1 },
  { key: "year", label: "Ano da descoberta", unit: "", min: "minDiscoveryYear", max: "maxDiscoveryYear", step: 1 },
];

export const DISCOVERY_METHODS = [
  "Transit",
  "Radial Velocity",
  "Microlensing",
  "Imaging",
  "Transit Timing Variations",
  "Eclipse Timing Variations",
  "Orbital Brightness Modulation",
  "Pulsar Timing",
  "Astrometry",
  "Pulsation Timing Variations",
  "Disk Kinematics",
];

export const METHOD_LABELS: Record<string, string> = {
  Transit: "Trânsito",
  "Radial Velocity": "Velocidade radial",
  Microlensing: "Microlente",
  Imaging: "Imagem direta",
  "Transit Timing Variations": "Variação no tempo de trânsito",
  "Eclipse Timing Variations": "Variação no tempo de eclipse",
  "Orbital Brightness Modulation": "Modulação de brilho orbital",
  "Pulsar Timing": "Tempo de pulsar",
  Astrometry: "Astrometria",
  "Pulsation Timing Variations": "Variação de pulsação",
  "Disk Kinematics": "Cinemática de disco",
};
export const methodLabel = (m: string | null) => (m ? METHOD_LABELS[m] ?? m : "—");

export const SPECTRAL_CLASSES = ["O", "B", "A", "F", "G", "K", "M"] as const;
export const SPECTRAL_COLORS: Record<string, string> = {
  O: "#9bb0ff", B: "#aabfff", A: "#cad7ff", F: "#f8f7ff", G: "#fff4ea", K: "#ffd2a1", M: "#ffad6b",
};

export const SORTS: { value: string; label: string }[] = [
  { value: "habitability", label: "Habitabilidade" },
  { value: "name", label: "Nome" },
  { value: "distance", label: "Distância" },
  { value: "radius", label: "Raio" },
  { value: "mass", label: "Massa" },
  { value: "temperature", label: "Temperatura" },
  { value: "period", label: "Período orbital" },
  { value: "semiMajorAxis", label: "Semi-eixo maior" },
  { value: "insolation", label: "Fluxo estelar" },
  { value: "discoveryYear", label: "Ano da descoberta" },
];

export const HAB_CLASSES: HabitabilityClass[] = ["High", "Moderate", "Low", "InsufficientData"];

export const DEFAULT_SORT = "habitability";
export const DEFAULT_DIR = "desc";
export const DEFAULT_PAGE_SIZE = 24;

/** Keys that are filters (not paging/sorting), used to count and clear active filters. */
export const FILTER_KEYS = ["search", "habitability", "discoveryMethod", "spectralClass", ...RANGES.flatMap((r) => [r.min, r.max])];

/** Builds the API query from the page URL, adding defaults the API would otherwise pick differently. */
export function toApiParams(sp: URLSearchParams): URLSearchParams {
  const p = new URLSearchParams();
  for (const [k, v] of sp) if (v !== "" && k !== "view") p.set(k, v);
  if (!p.has("sortBy")) p.set("sortBy", DEFAULT_SORT);
  if (!p.has("sortDir")) p.set("sortDir", DEFAULT_DIR);
  if (!p.has("pageSize")) p.set("pageSize", String(DEFAULT_PAGE_SIZE));
  if (p.has("minDistance") || p.has("maxDistance")) p.set("distanceUnit", "ly");
  return p;
}

export function listParam(sp: URLSearchParams, key: string): string[] {
  return (sp.get(key) ?? "").split(",").map((s) => s.trim()).filter(Boolean);
}
