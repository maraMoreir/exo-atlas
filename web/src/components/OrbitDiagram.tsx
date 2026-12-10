import { habitableZone, starColor } from "../lib/star";
import { num } from "../lib/format";
import { planetLook } from "../lib/planetLook";

interface Props {
  id: number;
  name: string;
  semiMajorAxisAu: number | null;
  periodDays: number | null;
  luminositySun: number | null;
  starTempK: number | null;
  tempK: number | null;
  radiusEarth: number | null;
}

const VIEW_SIZE = 420;
const CENTER = VIEW_SIZE / 2;
const INNER_RADIUS = 16;
const OUTER_RADIUS = CENTER - 14;

function ringPath(radius: number) {
  return `M ${CENTER - radius} ${CENTER} a ${radius} ${radius} 0 1 0 ${2 * radius} 0 a ${radius} ${radius} 0 1 0 ${-2 * radius} 0 Z`;
}

export function OrbitDiagram(props: Props) {
  const zone = habitableZone(props.luminositySun);
  const orbitAu = props.semiMajorAxisAu;
  const knownDistances = [orbitAu, zone?.[1], 1].filter((distance): distance is number => !!distance && distance > 0);
  const farthest = Math.max(...knownDistances) * 1.6;
  const nearest = Math.min(...knownDistances.concat(zone ? [zone[0]] : []), 0.02) / 1.6;
  const toRadius = (distanceAu: number) =>
    INNER_RADIUS + (OUTER_RADIUS - INNER_RADIUS) * (Math.log10(distanceAu) - Math.log10(nearest)) / (Math.log10(farthest) - Math.log10(nearest));
  const look = planetLook(props.id, props.tempK, props.radiusEarth);
  const starGlow = starColor(props.starTempK);
  const orbitSeconds = props.periodDays ? Math.min(60, Math.max(6, 6 + Math.log10(props.periodDays) * 9)) : 20;
  const ariaLabel = `Órbita de ${props.name}${orbitAu ? ` a ${num(orbitAu)} UA da estrela` : ""}, comparada à zona habitável e à órbita da Terra`;

  return (
    <figure className="orbit">
      <svg viewBox={`0 0 ${VIEW_SIZE} ${VIEW_SIZE}`} role="img" aria-label={ariaLabel}>
        <defs>
          <radialGradient id="o-star">
            <stop offset="0" stopColor="#fff" />
            <stop offset="0.35" stopColor={starGlow} />
            <stop offset="1" stopColor={starGlow} stopOpacity="0" />
          </radialGradient>
        </defs>
        {zone && <path className="orbit-hz" fillRule="evenodd" d={`${ringPath(toRadius(zone[1]))} ${ringPath(toRadius(zone[0]))}`} />}
        <circle className="orbit-earth" cx={CENTER} cy={CENTER} r={toRadius(1)} />
        <text className="orbit-label" x={CENTER} y={CENTER - toRadius(1) - 6} textAnchor="middle">órbita da Terra, 1 UA</text>
        <circle cx={CENTER} cy={CENTER} r={INNER_RADIUS * 1.2} fill="url(#o-star)" />
        {orbitAu && (
          <>
            <circle className="orbit-path" cx={CENTER} cy={CENTER} r={toRadius(orbitAu)} />
            <g className="orbit-runner" style={{ animationDuration: `${orbitSeconds}s`, transformOrigin: `${CENTER}px ${CENTER}px` }}>
              <circle cx={CENTER + toRadius(orbitAu)} cy={CENTER} r={7} fill={look.base} stroke={look.light} strokeWidth="1.5" />
            </g>
            <text className="orbit-label orbit-label--planet" x={CENTER} y={CENTER + toRadius(orbitAu) + 16} textAnchor="middle">{props.name}, {num(orbitAu)} UA</text>
          </>
        )}
      </svg>
      <figcaption>
        <span className="key key--hz" /> zona habitável estimada {zone ? `(${num(zone[0])} a ${num(zone[1])} UA)` : "(sem luminosidade da estrela)"}
        <span className="key key--earth" /> órbita da Terra
        <span className="orbit-scale">escala logarítmica</span>
      </figcaption>
    </figure>
  );
}
