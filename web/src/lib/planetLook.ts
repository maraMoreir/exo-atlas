/**
 * Procedural look for a planet when there is no photo (there never is a real one for an exoplanet):
 * colour from equilibrium temperature, banding for giants, size from radius. Deterministic per id.
 */
export interface PlanetLook {
  base: string;
  light: string;
  shade: string;
  atmosphere: string;
  banded: boolean;
  tilt: number;
  bandSeed: number;
  kind: string;
}

function hash(n: number) {
  let x = Math.imul(n ^ 0x9e3779b9, 0x85ebca6b);
  x ^= x >>> 13;
  x = Math.imul(x, 0xc2b2ae35);
  x ^= x >>> 16;
  return (x >>> 0) / 4294967295;
}

export function planetLook(id: number, tempK: number | null, radiusEarth: number | null, massEarth: number | null = null): PlanetLook {
  const r = hash(id);
  // without a radius, a mass above ~10 M⊕ almost always means a gas or ice giant
  const banded = radiusEarth !== null ? radiusEarth >= 3.5 : (massEarth ?? 0) >= 10;
  const t = tempK ?? 300;
  let base: string, light: string, shade: string, atmosphere: string, kind: string;

  if (banded) {
    if (t < 150) [base, light, shade, atmosphere, kind] = ["#5f8fd6", "#bfe0ff", "#13224a", "#7fb8ff", "Gigante gelado"];
    else if (t < 400) [base, light, shade, atmosphere, kind] = ["#c7a27a", "#f4e3c6", "#3a2416", "#ffd8a8", "Gigante gasoso"];
    else if (t < 1000) [base, light, shade, atmosphere, kind] = ["#d98552", "#ffd0a0", "#3b130a", "#ff9e6b", "Gigante morno"];
    else [base, light, shade, atmosphere, kind] = ["#ff6a3d", "#fff0c2", "#4a0a05", "#ff7a45", "Júpiter quente"];
  } else if (t < 180) [base, light, shade, atmosphere, kind] = ["#8fc4e8", "#f1fbff", "#14304a", "#b9e6ff", "Mundo gelado"];
  else if (t < 330) [base, light, shade, atmosphere, kind] = ["#2f7fb8", "#a9f0d8", "#081a33", "#7fe3ff", "Mundo temperado"];
  else if (t < 700) [base, light, shade, atmosphere, kind] = ["#c9884a", "#ffe0b0", "#2c1407", "#ffc07a", "Mundo desértico"];
  else if (t < 1500) [base, light, shade, atmosphere, kind] = ["#b3341f", "#ffb15c", "#250505", "#ff6a3d", "Mundo de lava"];
  else [base, light, shade, atmosphere, kind] = ["#ffd1a6", "#ffffff", "#6b1d0a", "#ffe2b0", "Mundo incandescente"];

  return { base, light, shade, atmosphere, banded, tilt: Math.round((r - 0.5) * 40), bandSeed: Math.round(r * 1000), kind };
}

/** Visual diameter in px, log-scaled so a 0.5 R⊕ rock and a 20 R⊕ giant both stay readable. */
export function planetDiameter(radiusEarth: number | null, min: number, max: number) {
  if (radiusEarth === null) return (min + max) / 2;
  const t = Math.min(1, Math.max(0, (Math.log10(radiusEarth) + 0.5) / 2)); // 0.3 R⊕ .. 30 R⊕
  return Math.round(min + (max - min) * t);
}
