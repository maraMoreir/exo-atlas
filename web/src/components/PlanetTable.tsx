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
          {items.map((planet) => (
            <tr key={planet.id}>
              <th scope="row">
                <Link to={`/planeta/${planet.id}`} className="ptable-name">
                  <Planet id={planet.id} tempK={planet.equilibriumTempK} radiusEarth={planet.radiusEarth} massEarth={planet.massEarth} size={22} />
                  <span>{planet.name}<small>{planet.hostStar}{planet.spectralType ? `, ${planet.spectralType}` : ""}</small></span>
                </Link>
              </th>
              <td><HabBadge cls={planet.habitabilityClass} score={planet.habitabilityScore} /></td>
              <td className="r">{num(planet.radiusEarth)}</td>
              <td className="r">{num(planet.massEarth)}</td>
              <td className="r">{num(planet.equilibriumTempK, 0)}</td>
              <td className="r">{num(planet.orbitalPeriodDays)}</td>
              <td className="r">{num(planet.distanceLightYears)}</td>
              <td>{methodLabel(planet.discoveryMethod)}{planet.discoveryYear ? `, ${planet.discoveryYear}` : ""}</td>
              <td><CompareToggle compact planet={{ id: planet.id, name: planet.name, radiusEarth: planet.radiusEarth, equilibriumTempK: planet.equilibriumTempK }} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
