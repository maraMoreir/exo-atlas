import { compareStore, MAX_COMPARE, useCompare, type PickedPlanet } from "../lib/compareStore";

export function CompareToggle({ planet, compact }: { planet: PickedPlanet; compact?: boolean }) {
  const picked = useCompare();
  const on = picked.some((p) => p.id === planet.id);
  const full = !on && picked.length >= MAX_COMPARE;
  return (
    <button
      type="button"
      className={`cmp-toggle ${on ? "is-on" : ""} ${compact ? "cmp-toggle--compact" : ""}`}
      aria-pressed={on}
      disabled={full}
      title={full ? `Já há ${MAX_COMPARE} planetas na comparação` : undefined}
      onClick={(e) => { e.preventDefault(); e.stopPropagation(); compareStore.toggle(planet); }}
    >
      <span aria-hidden="true" className="cmp-toggle-box" />
      {on ? "Na comparação" : "Comparar"}
    </button>
  );
}
