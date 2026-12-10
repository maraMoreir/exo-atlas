import { useSyncExternalStore } from "react";

export interface PickedPlanet { id: number; name: string; radiusEarth: number | null; equilibriumTempK: number | null }

const STORAGE_KEY = "exoatlas.compare";
export const MAX_COMPARE = 4;

let picked: PickedPlanet[] = readStoredSelection();
const listeners = new Set<() => void>();

function readStoredSelection(): PickedPlanet[] {
  try {
    const stored = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? "[]");
    return Array.isArray(stored) ? stored.slice(0, MAX_COMPARE) : [];
  } catch {
    return [];
  }
}

function setPicked(next: PickedPlanet[]) {
  picked = next;
  localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  listeners.forEach((listener) => listener());
}

export const compareStore = {
  toggle(planet: PickedPlanet) {
    if (picked.some((item) => item.id === planet.id)) setPicked(picked.filter((item) => item.id !== planet.id));
    else if (picked.length < MAX_COMPARE) setPicked([...picked, planet]);
  },
  remove(id: number) { setPicked(picked.filter((item) => item.id !== id)); },
  clear() { setPicked([]); },
  replace(planets: PickedPlanet[]) { setPicked(planets.slice(0, MAX_COMPARE)); },
};

export function useCompare() {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => picked,
  );
}
