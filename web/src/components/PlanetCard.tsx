import { Link } from "react-router";
import type { ExoplanetListItem } from "../api/types";
import { num } from "../lib/format";
import { planetDiameter, planetLook } from "../lib/planetLook";
import { CompareToggle } from "./CompareToggle";
import { HabBadge } from "./HabBadge";
import { Planet } from "./Planet";

export function PlanetCard({ planet }: { planet: ExoplanetListItem }) {
  const look = planetLook(planet.id, planet.equilibriumTempK, planet.radiusEarth, planet.massEarth);
  const picked = { id: planet.id, name: planet.name, radiusEarth: planet.radiusEarth, equilibriumTempK: planet.equilibriumTempK };
  return (
    <article className="pcard">
      <Link to={`/planeta/${planet.id}`} className="pcard-link">
        <div className="pcard-sky">
          <Planet id={planet.id} tempK={planet.equilibriumTempK} radiusEarth={planet.radiusEarth} massEarth={planet.massEarth} size={planetDiameter(planet.radiusEarth, 46, 112)} />
        </div>
        <div className="pcard-body">
          <h3>{planet.name}</h3>
          <p className="pcard-sub">{look.kind} em {planet.hostStar}{planet.spectralType ? `, estrela ${planet.spectralType}` : ""}</p>
          <dl className="pcard-stats">
            <StatValue label="Raio" value={planet.radiusEarth} unit="R⊕" />
            <StatValue label="Massa" value={planet.massEarth} unit="M⊕" />
            <StatValue label="Temp." value={planet.equilibriumTempK} unit="K" digits={0} />
            <StatValue label="Distância" value={planet.distanceLightYears} unit="anos-luz" />
          </dl>
        </div>
      </Link>
      <footer className="pcard-foot">
        <HabBadge cls={planet.habitabilityClass} score={planet.habitabilityScore} />
        <CompareToggle compact planet={picked} />
      </footer>
    </article>
  );
}

function StatValue({ label, value, unit, digits }: { label: string; value: number | null; unit: string; digits?: number }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{value === null ? <span className="unknown">sem dado</span> : <>{num(value, digits)}<small> {unit}</small></>}</dd>
    </div>
  );
}
