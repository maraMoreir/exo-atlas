import { compareStore, MAX_COMPARE, useCompare, type PickedPlanet } from "../lib/compareStore";

export function CompareToggle({ planet, compact }: { planet: PickedPlanet; compact?: boolean }) {
  const picked = useCompare();
  const selected = picked.some((pickedPlanet) => pickedPlanet.id === planet.id);
  const full = !selected && picked.length >= MAX_COMPARE;
  return (
    <button
      type="button"
      className={`cmp-toggle ${selected ? "is-on" : ""} ${compact ? "cmp-toggle--compact" : ""}`}
      aria-pressed={selected}
      disabled={full}
      title={full ? `Já há ${MAX_COMPARE} planetas na comparação` : undefined}
      onClick={(event) => {
        event.preventDefault();
        event.stopPropagation();
        compareStore.toggle(planet);
      }}
    >
      <span aria-hidden="true" className="cmp-toggle-box" />
      {selected ? "Na comparação" : "Comparar"}
    </button>
  );
}
