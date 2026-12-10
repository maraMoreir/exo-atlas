import { useEffect, useState } from "react";
import { useSearchParams } from "react-router";
import {
  DISCOVERY_METHODS, FILTER_KEYS, HAB_CLASSES, listParam, methodLabel, RANGES, SPECTRAL_CLASSES, SPECTRAL_COLORS,
  type RangeDef,
} from "../lib/filters";
import { HAB } from "../lib/habitability";

/** Updates one URL param after the user stops typing; any filter change sends the user back to page 1. */
function useUrlField(key: string, delay = 450) {
  const [sp, setSp] = useSearchParams();
  const urlValue = sp.get(key) ?? "";
  const [draft, setDraft] = useState(urlValue);
  useEffect(() => setDraft(urlValue), [urlValue]);
  useEffect(() => {
    if (draft === urlValue) return;
    const t = setTimeout(() => {
      setSp((prev) => {
        const n = new URLSearchParams(prev);
        if (draft.trim() === "") n.delete(key); else n.set(key, draft.trim());
        n.delete("page");
        return n;
      }, { replace: true });
    }, delay);
    return () => clearTimeout(t);
  }, [draft]); // eslint-disable-line react-hooks/exhaustive-deps
  return [draft, setDraft] as const;
}

function RangeField({ def }: { def: RangeDef }) {
  const [min, setMin] = useUrlField(def.min);
  const [max, setMax] = useUrlField(def.max);
  const id = `f-${def.key}`;
  return (
    <fieldset className="range">
      <legend id={id}>
        {def.label} {def.unit && <span className="unit">{def.unit}</span>}
      </legend>
      <div className="range-inputs">
        <input inputMode="decimal" type="number" step={def.step} placeholder="mín." aria-label={`${def.label}, mínimo`} value={min} onChange={(e) => setMin(e.target.value)} />
        <span aria-hidden="true">a</span>
        <input inputMode="decimal" type="number" step={def.step} placeholder="máx." aria-label={`${def.label}, máximo`} value={max} onChange={(e) => setMax(e.target.value)} />
      </div>
      {def.hint && <small>{def.hint}</small>}
    </fieldset>
  );
}

function useListParam(key: string) {
  const [sp, setSp] = useSearchParams();
  const values = listParam(sp, key);
  const toggle = (v: string) =>
    setSp((prev) => {
      const n = new URLSearchParams(prev);
      const cur = listParam(n, key);
      const next = cur.includes(v) ? cur.filter((x) => x !== v) : [...cur, v];
      if (next.length) n.set(key, next.join(",")); else n.delete(key);
      n.delete("page");
      return n;
    }, { replace: true });
  return [values, toggle] as const;
}

export function FilterPanel({ onClose }: { onClose?: () => void }) {
  const [sp, setSp] = useSearchParams();
  const [hab, toggleHab] = useListParam("habitability");
  const [methods, toggleMethod] = useListParam("discoveryMethod");
  const [spectral, toggleSpectral] = useListParam("spectralClass");
  const active = FILTER_KEYS.filter((k) => k !== "search" && sp.get(k)).length;

  const clear = () =>
    setSp((prev) => {
      const n = new URLSearchParams(prev);
      FILTER_KEYS.forEach((k) => k !== "search" && n.delete(k));
      n.delete("page");
      return n;
    });

  return (
    <div className="filters">
      <div className="filters-head">
        <h2>Filtros</h2>
        {active > 0 && <button className="link-btn" onClick={clear}>Limpar {active}</button>}
        {onClose && <button className="btn btn--ghost filters-close" onClick={onClose}>Ver resultados</button>}
      </div>

      <fieldset>
        <legend>Habitabilidade</legend>
        <div className="chips">
          {HAB_CLASSES.map((c) => (
            <label key={c} className="chip" style={{ "--hab": HAB[c].color } as React.CSSProperties}>
              <input type="checkbox" checked={hab.includes(c)} onChange={() => toggleHab(c)} />
              <i aria-hidden="true" />
              {HAB[c].label}
            </label>
          ))}
        </div>
      </fieldset>

      <fieldset>
        <legend>Classe espectral da estrela</legend>
        <div className="spectral">
          {SPECTRAL_CLASSES.map((c) => (
            <label key={c} className="spectral-opt" style={{ "--star": SPECTRAL_COLORS[c] } as React.CSSProperties}>
              <input type="checkbox" checked={spectral.includes(c)} onChange={() => toggleSpectral(c)} />
              <span>{c}</span>
            </label>
          ))}
        </div>
        <small>Das mais quentes (O) às mais frias (M). O Sol é G.</small>
      </fieldset>

      {RANGES.map((r) => <RangeField key={r.key} def={r} />)}

      <fieldset>
        <legend>Método de descoberta</legend>
        <div className="checklist">
          {DISCOVERY_METHODS.map((m) => (
            <label key={m}>
              <input type="checkbox" checked={methods.includes(m)} onChange={() => toggleMethod(m)} />
              {methodLabel(m)}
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
        onChange={(e) => setValue(e.target.value)}
      />
    </div>
  );
}
