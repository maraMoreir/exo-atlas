import { useSyncExternalStore } from "react";

export interface PickedPlanet { id: number; name: string; radiusEarth: number | null; equilibriumTempK: number | null }

const KEY = "exoatlas.compare";
export const MAX_COMPARE = 4;
let state: PickedPlanet[] = read();
const listeners = new Set<() => void>();

function read(): PickedPlanet[] {
  try {
    const v = JSON.parse(localStorage.getItem(KEY) ?? "[]");
    return Array.isArray(v) ? v.slice(0, MAX_COMPARE) : [];
  } catch {
    return [];
  }
}

function set(next: PickedPlanet[]) {
  state = next;
  localStorage.setItem(KEY, JSON.stringify(next));
  listeners.forEach((l) => l());
}

export const compareStore = {
  toggle(p: PickedPlanet) {
    if (state.some((x) => x.id === p.id)) set(state.filter((x) => x.id !== p.id));
    else if (state.length < MAX_COMPARE) set([...state, p]);
  },
  remove(id: number) { set(state.filter((x) => x.id !== id)); },
  clear() { set([]); },
  replace(list: PickedPlanet[]) { set(list.slice(0, MAX_COMPARE)); },
};

export function useCompare() {
  return useSyncExternalStore(
    (cb) => { listeners.add(cb); return () => listeners.delete(cb); },
    () => state,
  );
}
