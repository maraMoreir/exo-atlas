function clampChannel(value: number) {
  return Math.round(Math.min(255, Math.max(0, value)));
}

/** Approximate visible colour of a star from its effective temperature (blackbody, Tanner Helland fit). */
export function starColor(effectiveTempK: number | null | undefined): string {
  const scaled = Math.min(40000, Math.max(1000, effectiveTempK ?? 5800)) / 100;

  const red = scaled <= 66 ? 255 : 329.7 * (scaled - 60) ** -0.1332;
  const green = scaled <= 66 ? 99.47 * Math.log(scaled) - 161.12 : 288.12 * (scaled - 60) ** -0.0755;
  const blue = scaled >= 66 ? 255 : scaled <= 19 ? 0 : 138.52 * Math.log(scaled - 10) - 305.04;

  return `rgb(${clampChannel(red)}, ${clampChannel(green)}, ${clampChannel(blue)})`;
}

/** Conservative habitable zone, AU, from luminosity in L☉ (simple flux limits 1.1 and 0.53 S⊕). */
export function habitableZone(luminositySun: number | null | undefined): [number, number] | null {
  if (!luminositySun || luminositySun <= 0) return null;
  return [Math.sqrt(luminositySun / 1.1), Math.sqrt(luminositySun / 0.53)];
}
