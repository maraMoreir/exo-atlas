import { Link } from "react-router";
import type { ExoplanetListItem } from "../api/types";
import { num } from "../lib/format";
import { planetDiameter, planetLook } from "../lib/planetLook";
import { CompareToggle } from "./CompareToggle";
import { HabBadge } from "./HabBadge";
import { Planet } from "./Planet";

export function PlanetCard({ p }: { p: ExoplanetListItem }) {
  const look = planetLook(p.id, p.equilibriumTempK, p.radiusEarth, p.massEarth);
  return (
    <article className="pcard">
      <Link to={`/planeta/${p.id}`} className="pcard-link">
        <div className="pcard-sky">
          <Planet id={p.id} tempK={p.equilibriumTempK} radiusEarth={p.radiusEarth} massEarth={p.massEarth} size={planetDiameter(p.radiusEarth, 46, 112)} />
        </div>
        <div className="pcard-body">
          <h3>{p.name}</h3>
          <p className="pcard-sub">{look.kind} em {p.hostStar}{p.spectralType ? `, estrela ${p.spectralType}` : ""}</p>
          <dl className="pcard-stats">
            <Val label="Raio" v={p.radiusEarth} unit="R⊕" />
            <Val label="Massa" v={p.massEarth} unit="M⊕" />
            <Val label="Temp." v={p.equilibriumTempK} unit="K" digits={0} />
            <Val label="Distância" v={p.distanceLightYears} unit="anos-luz" />
          </dl>
        </div>
      </Link>
      <footer className="pcard-foot">
        <HabBadge cls={p.habitabilityClass} score={p.habitabilityScore} />
        <CompareToggle compact planet={{ id: p.id, name: p.name, radiusEarth: p.radiusEarth, equilibriumTempK: p.equilibriumTempK }} />
      </footer>
    </article>
  );
}

function Val({ label, v, unit, digits }: { label: string; v: number | null; unit: string; digits?: number }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{v === null ? <span className="unknown">sem dado</span> : <>{num(v, digits)}<small> {unit}</small></>}</dd>
    </div>
  );
}
