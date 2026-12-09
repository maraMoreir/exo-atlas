import type { HabitabilityClass } from "../api/types";

export const HAB: Record<HabitabilityClass, { label: string; color: string; hint: string }> = {
  High: { label: "Alta", color: "var(--hab-high)", hint: "Temperatura, energia recebida e tamanho perto dos da Terra." },
  Moderate: { label: "Moderada", color: "var(--hab-moderate)", hint: "Parte das condições está numa faixa favorável." },
  Low: { label: "Baixa", color: "var(--hab-low)", hint: "Condições longe das da Terra." },
  InsufficientData: { label: "Dados insuficientes", color: "var(--hab-none)", hint: "Faltam medições para calcular o índice." },
};

export const HAB_ORDER: HabitabilityClass[] = ["High", "Moderate", "Low", "InsufficientData"];

/** Field names reported in habitability.missingFields / measurements.derivedFields, in Portuguese. */
export const FIELD_LABELS: Record<string, string> = {
  equilibriumTemperature: "temperatura de equilíbrio",
  stellarFlux: "fluxo estelar",
  insolation: "fluxo estelar",
  semiMajorAxis: "semi-eixo maior",
  stellarLuminosity: "luminosidade da estrela",
  radius: "raio",
  mass: "massa",
};

export const fieldLabel = (f: string) => FIELD_LABELS[f] ?? f;
