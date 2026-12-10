import { Link, useLocation } from "react-router";
import { compareStore, MAX_COMPARE, useCompare } from "../lib/compareStore";
import { Planet } from "./Planet";

export function CompareDock() {
  const picked = useCompare();
  const { pathname } = useLocation();
  if (picked.length === 0 || pathname.startsWith("/comparar")) return null;

  const ready = picked.length >= 2;
  const emptySlots = Array.from({ length: MAX_COMPARE - picked.length }, (_unused, slotIndex) => slotIndex);
  return (
    <aside className="dock" aria-label="Planetas para comparar">
      <ul>
        {picked.map((planet) => (
          <li key={planet.id}>
            <Planet id={planet.id} tempK={planet.equilibriumTempK} radiusEarth={planet.radiusEarth} size={26} />
            <span>{planet.name}</span>
            <button className="dock-x" onClick={() => compareStore.remove(planet.id)} aria-label={`Tirar ${planet.name} da comparação`}>×</button>
          </li>
        ))}
        {emptySlots.map((slotIndex) => <li key={`empty-${slotIndex}`} className="dock-empty" aria-hidden="true" />)}
      </ul>
      {ready ? (
        <Link className="btn btn--accent" to={`/comparar?ids=${picked.map((planet) => planet.id).join(",")}`}>Comparar {picked.length}</Link>
      ) : (
        <span className="dock-hint">Escolha mais um planeta</span>
      )}
    </aside>
  );
}
