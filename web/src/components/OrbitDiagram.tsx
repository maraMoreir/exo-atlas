import { habitableZone, starColor } from "../lib/star";
import { num } from "../lib/format";
import { planetLook } from "../lib/planetLook";

interface Props {
  id: number;
  name: string;
  semiMajorAxisAu: number | null;
  periodDays: number | null;
  luminositySun: number | null;
  teff: number | null;
  tempK: number | null;
  radiusEarth: number | null;
}

/**
 * Top-down view of the system on a log-radial scale (orbits span four orders of magnitude):
 * the star, the planet's orbit, the habitable zone and Earth's orbit as a yardstick.
 */
export function OrbitDiagram(p: Props) {
  const S = 420, C = S / 2, R0 = 16, R1 = C - 14;
  const hz = habitableZone(p.luminositySun);
  const a = p.semiMajorAxisAu;
  const known = [a, hz?.[1], 1].filter((x): x is number => !!x && x > 0);
  const hi = Math.max(...known) * 1.6;
  const lo = Math.min(...known.concat(hz ? [hz[0]] : []), 0.02) / 1.6;
  const rad = (au: number) => R0 + (R1 - R0) * (Math.log10(au) - Math.log10(lo)) / (Math.log10(hi) - Math.log10(lo));
  const look = planetLook(p.id, p.tempK, p.radiusEarth);
  const star = starColor(p.teff);
  // animation: period mapped to a few seconds, preserving the order of magnitude a little
  const spin = p.periodDays ? Math.min(60, Math.max(6, 6 + Math.log10(p.periodDays) * 9)) : 20;

  return (
    <figure className="orbit">
      <svg viewBox={`0 0 ${S} ${S}`} role="img" aria-label={`Órbita de ${p.name}${a ? ` a ${num(a)} UA da estrela` : ""}, comparada à zona habitável e à órbita da Terra`}>
        <defs>
          <radialGradient id="o-star">
            <stop offset="0" stopColor="#fff" />
            <stop offset="0.35" stopColor={star} />
            <stop offset="1" stopColor={star} stopOpacity="0" />
          </radialGradient>
        </defs>
        {hz && (
          <path
            className="orbit-hz"
            fillRule="evenodd"
            d={`M ${C - rad(hz[1])} ${C} a ${rad(hz[1])} ${rad(hz[1])} 0 1 0 ${2 * rad(hz[1])} 0 a ${rad(hz[1])} ${rad(hz[1])} 0 1 0 ${-2 * rad(hz[1])} 0 Z
                M ${C - rad(hz[0])} ${C} a ${rad(hz[0])} ${rad(hz[0])} 0 1 0 ${2 * rad(hz[0])} 0 a ${rad(hz[0])} ${rad(hz[0])} 0 1 0 ${-2 * rad(hz[0])} 0 Z`}
          />
        )}
        <circle className="orbit-earth" cx={C} cy={C} r={rad(1)} />
        <text className="orbit-label" x={C} y={C - rad(1) - 6} textAnchor="middle">órbita da Terra, 1 UA</text>
        <circle cx={C} cy={C} r={R0 * 1.2} fill="url(#o-star)" />
        {a && (
          <>
            <circle className="orbit-path" cx={C} cy={C} r={rad(a)} />
            <g className="orbit-runner" style={{ animationDuration: `${spin}s`, transformOrigin: `${C}px ${C}px` }}>
              <circle cx={C + rad(a)} cy={C} r={7} fill={look.base} stroke={look.light} strokeWidth="1.5" />
            </g>
            <text className="orbit-label orbit-label--planet" x={C} y={C + rad(a) + 16} textAnchor="middle">{p.name}, {num(a)} UA</text>
          </>
        )}
      </svg>
      <figcaption>
        <span className="key key--hz" /> zona habitável estimada {hz ? `(${num(hz[0])} a ${num(hz[1])} UA)` : "(sem luminosidade da estrela)"}
        <span className="key key--earth" /> órbita da Terra
        <span className="orbit-scale">escala logarítmica</span>
      </figcaption>
    </figure>
  );
}
