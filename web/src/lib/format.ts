const nf = (max: number) => new Intl.NumberFormat("pt-BR", { maximumFractionDigits: max });
const cache = new Map<number, Intl.NumberFormat>();
function fmt(max: number) {
  let f = cache.get(max);
  if (!f) cache.set(max, (f = nf(max)));
  return f;
}

/** Formats a number with sensible precision for its magnitude; null renders as an em dash. */
export function num(v: number | null | undefined, digits?: number): string {
  if (v === null || v === undefined || Number.isNaN(v)) return "—";
  if (digits !== undefined) return fmt(digits).format(v);
  const a = Math.abs(v);
  if (a !== 0 && a < 0.01) return v.toExponential(1).replace(".", ",");
  if (a < 10) return fmt(2).format(v);
  if (a < 1000) return fmt(1).format(v);
  return fmt(0).format(v);
}

export function withUnit(v: number | null | undefined, unit: string, digits?: number) {
  return v === null || v === undefined ? "—" : `${num(v, digits)} ${unit}`;
}

export function ratio(v: number | null | undefined) {
  return v === null || v === undefined ? "—" : `${num(v)}×`;
}

export function kelvinToCelsius(k: number | null | undefined) {
  return k === null || k === undefined ? null : k - 273.15;
}
