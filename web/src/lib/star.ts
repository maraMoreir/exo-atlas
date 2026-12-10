/** Approximate visible colour of a star from its effective temperature (blackbody, Tanner Helland fit). */
export function starColor(teff: number | null | undefined): string {
  const t = Math.min(40000, Math.max(1000, teff ?? 5800)) / 100;
  let r: number, g: number, b: number;
  if (t <= 66) { r = 255; g = 99.47 * Math.log(t) - 161.12; } else { r = 329.7 * (t - 60) ** -0.1332; g = 288.12 * (t - 60) ** -0.0755; }
  if (t >= 66) b = 255; else if (t <= 19) b = 0; else b = 138.52 * Math.log(t - 10) - 305.04;
  const c = (v: number) => Math.round(Math.min(255, Math.max(0, v)));
  return `rgb(${c(r)}, ${c(g)}, ${c(b)})`;
}

/** Conservative habitable zone, AU, from luminosity in L☉ (simple flux limits 1.1 and 0.53 S⊕). */
export function habitableZone(lum: number | null | undefined): [number, number] | null {
  if (!lum || lum <= 0) return null;
  return [Math.sqrt(lum / 1.1), Math.sqrt(lum / 0.53)];
}
