import { Link, useLocation } from "react-router";
import { compareStore, MAX_COMPARE, useCompare } from "../lib/compareStore";
import { Planet } from "./Planet";

/** Floating tray with the planets picked for comparison; follows the user across pages. */
export function CompareDock() {
  const picked = useCompare();
  const { pathname } = useLocation();
  if (picked.length === 0 || pathname.startsWith("/comparar")) return null;
  const ready = picked.length >= 2;
  return (
    <aside className="dock" aria-label="Planetas para comparar">
      <ul>
        {picked.map((p) => (
          <li key={p.id}>
            <Planet id={p.id} tempK={p.equilibriumTempK} radiusEarth={p.radiusEarth} size={26} />
            <span>{p.name}</span>
            <button className="dock-x" onClick={() => compareStore.remove(p.id)} aria-label={`Tirar ${p.name} da comparação`}>×</button>
          </li>
        ))}
        {Array.from({ length: MAX_COMPARE - picked.length }, (_, i) => <li key={`e${i}`} className="dock-empty" aria-hidden="true" />)}
      </ul>
      {ready ? (
        <Link className="btn btn--accent" to={`/comparar?ids=${picked.map((p) => p.id).join(",")}`}>Comparar {picked.length}</Link>
      ) : (
        <span className="dock-hint">Escolha mais um planeta</span>
      )}
    </aside>
  );
}
