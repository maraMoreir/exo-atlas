const formatters = new Map<number, Intl.NumberFormat>();

function formatterFor(maxFractionDigits: number) {
  let formatter = formatters.get(maxFractionDigits);
  if (!formatter) {
    formatter = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: maxFractionDigits });
    formatters.set(maxFractionDigits, formatter);
  }
  return formatter;
}

const isMissing = (value: number | null | undefined): value is null | undefined => value === null || value === undefined;

export function num(value: number | null | undefined, digits?: number): string {
  if (isMissing(value) || Number.isNaN(value)) return "—";
  if (digits !== undefined) return formatterFor(digits).format(value);
  const magnitude = Math.abs(value);
  if (magnitude !== 0 && magnitude < 0.01) return value.toExponential(1).replace(".", ",");
  if (magnitude < 10) return formatterFor(2).format(value);
  if (magnitude < 1000) return formatterFor(1).format(value);
  return formatterFor(0).format(value);
}

export function withUnit(value: number | null | undefined, unit: string, digits?: number) {
  return isMissing(value) ? "—" : `${num(value, digits)} ${unit}`;
}

export function ratio(value: number | null | undefined) {
  return isMissing(value) ? "—" : `${num(value)}×`;
}

export function kelvinToCelsius(kelvin: number | null | undefined) {
  return isMissing(kelvin) ? null : kelvin - 273.15;
}
