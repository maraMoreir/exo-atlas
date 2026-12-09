// Mirrors src/ExoAtlas.Infrastructure/Queries/Dtos.cs (JSON camelCase, enums as strings, nulls = unknown).

export type HabitabilityClass = "High" | "Moderate" | "Low" | "InsufficientData";

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  sortBy: string;
  sortDir: "Asc" | "Desc";
}

export interface ExoplanetListItem {
  id: number;
  name: string;
  hostStar: string;
  spectralType: string | null;
  discoveryMethod: string | null;
  discoveryYear: number | null;
  radiusEarth: number | null;
  massEarth: number | null;
  orbitalPeriodDays: number | null;
  semiMajorAxisAu: number | null;
  equilibriumTempK: number | null;
  insolationEarth: number | null;
  distanceLightYears: number | null;
  distanceParsecs: number | null;
  habitabilityScore: number | null;
  habitabilityClass: HabitabilityClass;
  habitabilityLabel: string;
  radiusVsEarth: number | null;
  massVsEarth: number | null;
  thumbnailUrl: string | null;
}

export interface HostStar {
  id: number;
  name: string;
  spectralType: string | null;
  spectralClass: string | null;
  effectiveTempK: number | null;
  radiusSun: number | null;
  massSun: number | null;
  luminositySun: number | null;
  metallicity: number | null;
  distanceParsecs: number | null;
  distanceLightYears: number | null;
  rightAscensionDeg: number | null;
  declinationDeg: number | null;
  starsInSystem: number | null;
  planetsInSystem: number | null;
}

export interface Measurements {
  radiusEarth: number | null;
  massEarth: number | null;
  orbitalPeriodDays: number | null;
  semiMajorAxisAu: number | null;
  eccentricity: number | null;
  equilibriumTempK: number | null;
  insolationEarth: number | null;
  distanceParsecs: number | null;
  distanceLightYears: number | null;
  derivedFields: string[];
}

export interface Habitability {
  score: number | null;
  class: HabitabilityClass;
  label: string;
  temperatureComponent: number | null;
  energyComponent: number | null;
  sizeComponent: number | null;
  missingFields: string[];
}

export interface RatioPair { vsEarth: number | null; vsJupiter: number | null }

export interface Media {
  nasaId: string;
  topic: string;
  title: string;
  description: string | null;
  previewUrl: string | null;
  detailsUrl: string;
  center: string | null;
  dateCreated: string | null;
}

export interface ExoplanetDetail {
  id: number;
  name: string;
  discoveryMethod: string | null;
  discoveryYear: number | null;
  discoveryFacility: string | null;
  measurements: Measurements;
  hostStar: HostStar;
  habitability: Habitability;
  habitabilityDisclaimer: string;
  comparison: { radius: RatioPair; mass: RatioPair; orbitalPeriod: RatioPair; semiMajorAxis: RatioPair };
  media: Media[];
  sourceUpdatedAt: string | null;
  importedAt: string;
}

export interface CompareBody { id: string; name: string; kind: "exoplanet" | "reference" }
export interface CompareValue { bodyId: string; value: number | null; ratioToEarth: number | null; normalized: number | null }
export interface CompareMetric { key: string; label: string; unit: string; scale: "log" | "linear"; values: CompareValue[] }
export interface CompareResult { bodies: CompareBody[]; metrics: CompareMetric[]; matrix: (number | null)[][] }

export interface ValidationProblem { title?: string; status?: number; detail?: string; errors?: Record<string, string[]> }
