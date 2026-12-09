import { Link } from "react-router";
import type { ExoplanetListItem } from "../api/types";
import { num } from "../lib/format";
import { methodLabel } from "../lib/filters";
import { CompareToggle } from "./CompareToggle";
import { HabBadge } from "./HabBadge";
import { Planet } from "./Planet";

export function PlanetTable({ items }: { items: ExoplanetListItem[] }) {
  return (
    <div className="table-wrap">
      <table className="ptable">
        <thead>
          <tr>
            <th scope="col">Planeta</th>
            <th scope="col">Habitabilidade</th>
            <th scope="col" className="r">Raio R⊕</th>
            <th scope="col" className="r">Massa M⊕</th>
            <th scope="col" className="r">Temp. K</th>
            <th scope="col" className="r">Período, dias</th>
            <th scope="col" className="r">Distância, al</th>
            <th scope="col">Descoberta</th>
            <th scope="col"><span className="sr">Comparar</span></th>
          </tr>
        </thead>
        <tbody>
          {items.map((p) => (
            <tr key={p.id}>
              <th scope="row">
                <Link to={`/planeta/${p.id}`} className="ptable-name">
                  <Planet id={p.id} tempK={p.equilibriumTempK} radiusEarth={p.radiusEarth} massEarth={p.massEarth} size={22} />
                  <span>{p.name}<small>{p.hostStar}{p.spectralType ? `, ${p.spectralType}` : ""}</small></span>
                </Link>
              </th>
              <td><HabBadge cls={p.habitabilityClass} score={p.habitabilityScore} /></td>
              <td className="r">{num(p.radiusEarth)}</td>
              <td className="r">{num(p.massEarth)}</td>
              <td className="r">{num(p.equilibriumTempK, 0)}</td>
              <td className="r">{num(p.orbitalPeriodDays)}</td>
              <td className="r">{num(p.distanceLightYears)}</td>
              <td>{methodLabel(p.discoveryMethod)}{p.discoveryYear ? `, ${p.discoveryYear}` : ""}</td>
              <td><CompareToggle compact planet={{ id: p.id, name: p.name, radiusEarth: p.radiusEarth, equilibriumTempK: p.equilibriumTempK }} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
