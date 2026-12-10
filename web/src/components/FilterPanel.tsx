import { useEffect, useState } from "react";
import { useSearchParams } from "react-router";
import {
  DISCOVERY_METHODS, FILTER_KEYS, HAB_CLASSES, listParam, methodLabel, RANGES, SPECTRAL_CLASSES, SPECTRAL_COLORS,
  type RangeDef,
} from "../lib/filters";
import { HAB } from "../lib/habitability";

/** Updates one URL param after the user stops typing; any filter change sends the user back to page 1. */
function useUrlField(key: string, delayMs = 450) {
  const [searchParams, setSearchParams] = useSearchParams();
  const urlValue = searchParams.get(key) ?? "";
  const [draft, setDraft] = useState(urlValue);

  useEffect(() => setDraft(urlValue), [urlValue]);
  useEffect(() => {
    if (draft === urlValue) return;
    const timeout = setTimeout(() => {
      setSearchParams((previous) => {
        const next = new URLSearchParams(previous);
        const value = draft.trim();
        if (value === "") next.delete(key); else next.set(key, value);
        next.delete("page");
        return next;
      }, { replace: true });
    }, delayMs);
    return () => clearTimeout(timeout);
  }, [draft, urlValue, key, delayMs, setSearchParams]);

  return [draft, setDraft] as const;
}

function useListParam(key: string) {
  const [searchParams, setSearchParams] = useSearchParams();
  const values = listParam(searchParams, key);
  const toggle = (value: string) =>
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      const current = listParam(next, key);
      const updated = current.includes(value) ? current.filter((item) => item !== value) : [...current, value];
      if (updated.length) next.set(key, updated.join(",")); else next.delete(key);
      next.delete("page");
      return next;
    }, { replace: true });
  return [values, toggle] as const;
}

function RangeField({ range }: { range: RangeDef }) {
  const [minimum, setMinimum] = useUrlField(range.min);
  const [maximum, setMaximum] = useUrlField(range.max);
  return (
    <fieldset className="range">
      <legend id={`f-${range.key}`}>
        {range.label} {range.unit && <span className="unit">{range.unit}</span>}
      </legend>
      <div className="range-inputs">
        <input inputMode="decimal" type="number" step={range.step} placeholder="mín." aria-label={`${range.label}, mínimo`} value={minimum} onChange={(event) => setMinimum(event.target.value)} />
        <span aria-hidden="true">a</span>
        <input inputMode="decimal" type="number" step={range.step} placeholder="máx." aria-label={`${range.label}, máximo`} value={maximum} onChange={(event) => setMaximum(event.target.value)} />
      </div>
      {range.hint && <small>{range.hint}</small>}
    </fieldset>
  );
}

export function FilterPanel({ onClose }: { onClose?: () => void }) {
  const [searchParams, setSearchParams] = useSearchParams();
  const [habitabilityClasses, toggleHabitability] = useListParam("habitability");
  const [methods, toggleMethod] = useListParam("discoveryMethod");
  const [spectralClasses, toggleSpectral] = useListParam("spectralClass");
  const nonSearchKeys = FILTER_KEYS.filter((key) => key !== "search");
  const activeCount = nonSearchKeys.filter((key) => searchParams.get(key)).length;

  const clearFilters = () =>
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      nonSearchKeys.forEach((key) => next.delete(key));
      next.delete("page");
      return next;
    });

  return (
    <div className="filters">
      <div className="filters-head">
        <h2>Filtros</h2>
        {activeCount > 0 && <button className="link-btn" onClick={clearFilters}>Limpar {activeCount}</button>}
        {onClose && <button className="btn btn--ghost filters-close" onClick={onClose}>Ver resultados</button>}
      </div>

      <fieldset>
        <legend>Habitabilidade</legend>
        <div className="chips">
          {HAB_CLASSES.map((habitabilityClass) => (
            <label key={habitabilityClass} className="chip" style={{ "--hab": HAB[habitabilityClass].color } as React.CSSProperties}>
              <input type="checkbox" checked={habitabilityClasses.includes(habitabilityClass)} onChange={() => toggleHabitability(habitabilityClass)} />
              <i aria-hidden="true" />
              {HAB[habitabilityClass].label}
            </label>
          ))}
        </div>
      </fieldset>

      <fieldset>
        <legend>Classe espectral da estrela</legend>
        <div className="spectral">
          {SPECTRAL_CLASSES.map((spectralClass) => (
            <label key={spectralClass} className="spectral-opt" style={{ "--star": SPECTRAL_COLORS[spectralClass] } as React.CSSProperties}>
              <input type="checkbox" checked={spectralClasses.includes(spectralClass)} onChange={() => toggleSpectral(spectralClass)} />
              <span>{spectralClass}</span>
            </label>
          ))}
        </div>
        <small>Das mais quentes (O) às mais frias (M). O Sol é G.</small>
      </fieldset>

      {RANGES.map((range) => <RangeField key={range.key} range={range} />)}

      <fieldset>
        <legend>Método de descoberta</legend>
        <div className="checklist">
          {DISCOVERY_METHODS.map((method) => (
            <label key={method}>
              <input type="checkbox" checked={methods.includes(method)} onChange={() => toggleMethod(method)} />
              {methodLabel(method)}
            </label>
          ))}
        </div>
      </fieldset>
    </div>
  );
}

export function SearchBox({ autoFocus }: { autoFocus?: boolean }) {
  const [value, setValue] = useUrlField("search", 350);
  return (
    <div className="searchbox">
      <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="7" /><path d="m20 20-3.5-3.5" /></svg>
      <input
        type="search"
        autoFocus={autoFocus}
        placeholder="Buscar planeta ou estrela, ex.: TRAPPIST"
        aria-label="Buscar planeta ou estrela"
        value={value}
        onChange={(event) => setValue(event.target.value)}
      />
    </div>
  );
}
