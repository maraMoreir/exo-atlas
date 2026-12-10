import type { CSSProperties } from "react";
import { planetLook } from "../lib/planetLook";

interface Props {
  id: number;
  tempK: number | null;
  radiusEarth: number | null;
  massEarth?: number | null;
  size: number;
  spin?: boolean;
  className?: string;
}

/** A procedurally shaded globe: no exoplanet has a real photo, so its look comes from its own measurements. */
export function Planet({ id, tempK, radiusEarth, massEarth = null, size, spin, className }: Props) {
  const l = planetLook(id, tempK, radiusEarth, massEarth);
  const style = {
    "--size": `${size}px`,
    "--base": l.base,
    "--light": l.light,
    "--shade": l.shade,
    "--atmo": l.atmosphere,
    "--tilt": `${l.tilt}deg`,
    "--band-offset": `${l.bandSeed % 37}%`,
  } as CSSProperties;
  return (
    <div className={`planet ${l.banded ? "planet--banded" : "planet--rocky"} ${spin ? "planet--spin" : ""} ${className ?? ""}`} style={style} aria-hidden="true">
      <div className="planet-surface" />
      <div className="planet-shade" />
    </div>
  );
}
