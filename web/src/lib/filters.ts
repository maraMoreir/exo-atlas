import type { HabitabilityClass } from "../api/types";

export interface RangeDef { key: string; label: string; unit: string; min: string; max: string; step?: number; hint?: string }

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
export const methodLabel = (method: string | null) => (method ? METHOD_LABELS[method] ?? method : "—");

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

export const FILTER_KEYS = ["search", "habitability", "discoveryMethod", "spectralClass", ...RANGES.flatMap((range) => [range.min, range.max])];

export function toApiParams(pageParams: URLSearchParams): URLSearchParams {
  const apiParams = new URLSearchParams();
  for (const [key, value] of pageParams) if (value !== "" && key !== "view") apiParams.set(key, value);
  if (!apiParams.has("sortBy")) apiParams.set("sortBy", DEFAULT_SORT);
  if (!apiParams.has("sortDir")) apiParams.set("sortDir", DEFAULT_DIR);
  if (!apiParams.has("pageSize")) apiParams.set("pageSize", String(DEFAULT_PAGE_SIZE));
  if (apiParams.has("minDistance") || apiParams.has("maxDistance")) apiParams.set("distanceUnit", "ly");
  return apiParams;
}

export function listParam(params: URLSearchParams, key: string): string[] {
  return (params.get(key) ?? "").split(",").map((value) => value.trim()).filter(Boolean);
}
