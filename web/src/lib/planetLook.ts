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

function hash(seed: number) {
  let mixed = Math.imul(seed ^ 0x9e3779b9, 0x85ebca6b);
  mixed ^= mixed >>> 13;
  mixed = Math.imul(mixed, 0xc2b2ae35);
  mixed ^= mixed >>> 16;
  return (mixed >>> 0) / 4294967295;
}

export function planetLook(id: number, tempK: number | null, radiusEarth: number | null, massEarth: number | null = null): PlanetLook {
  const randomness = hash(id);
  const banded = radiusEarth !== null ? radiusEarth >= 3.5 : (massEarth ?? 0) >= 10;
  const temperature = tempK ?? 300;
  let base: string, light: string, shade: string, atmosphere: string, kind: string;

  if (banded) {
    if (temperature < 150) [base, light, shade, atmosphere, kind] = ["#5f8fd6", "#bfe0ff", "#13224a", "#7fb8ff", "Gigante gelado"];
    else if (temperature < 400) [base, light, shade, atmosphere, kind] = ["#c7a27a", "#f4e3c6", "#3a2416", "#ffd8a8", "Gigante gasoso"];
    else if (temperature < 1000) [base, light, shade, atmosphere, kind] = ["#d98552", "#ffd0a0", "#3b130a", "#ff9e6b", "Gigante morno"];
    else [base, light, shade, atmosphere, kind] = ["#ff6a3d", "#fff0c2", "#4a0a05", "#ff7a45", "Júpiter quente"];
  } else if (temperature < 180) [base, light, shade, atmosphere, kind] = ["#8fc4e8", "#f1fbff", "#14304a", "#b9e6ff", "Mundo gelado"];
  else if (temperature < 330) [base, light, shade, atmosphere, kind] = ["#2f7fb8", "#a9f0d8", "#081a33", "#7fe3ff", "Mundo temperado"];
  else if (temperature < 700) [base, light, shade, atmosphere, kind] = ["#c9884a", "#ffe0b0", "#2c1407", "#ffc07a", "Mundo desértico"];
  else if (temperature < 1500) [base, light, shade, atmosphere, kind] = ["#b3341f", "#ffb15c", "#250505", "#ff6a3d", "Mundo de lava"];
  else [base, light, shade, atmosphere, kind] = ["#ffd1a6", "#ffffff", "#6b1d0a", "#ffe2b0", "Mundo incandescente"];

  return { base, light, shade, atmosphere, banded, tilt: Math.round((randomness - 0.5) * 40), bandSeed: Math.round(randomness * 1000), kind };
}

export function planetDiameter(radiusEarth: number | null, min: number, max: number) {
  if (radiusEarth === null) return (min + max) / 2;
  const progress = Math.min(1, Math.max(0, (Math.log10(radiusEarth) + 0.5) / 2));
  return Math.round(min + (max - min) * progress);
}
