import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import type { CompareResult } from "../api/types";
import { MetricBars } from "../components/MetricBars";
import { Planet } from "../components/Planet";
import { RadarChart, type Series } from "../components/RadarChart";
import { ErrorPanel, Loading } from "../components/States";
import { compareStore, MAX_COMPARE, useCompare, type PickedPlanet } from "../lib/compareStore";
import { num } from "../lib/format";
import { useDebounced } from "../lib/useDebounced";

const PLANET_COLORS = ["#ffb35c", "#a68bff", "#5ef2b5", "#ff7ab8"];
const REFERENCE_COLORS: Record<string, string> = { earth: "#7fd4ff", jupiter: "#d9b48a" };
const FALLBACK_REFERENCE_COLOR = "#ccc";
const PLACEHOLDER_NAME_PREFIX = "#";

function parseIds(rawIds: string | null) {
  return (rawIds ?? "")
    .split(",")
    .map(Number)
    .filter((id) => Number.isInteger(id) && id > 0)
    .slice(0, MAX_COMPARE);
}

function toPicked(planet: { id: number; name: string; radiusEarth: number | null; equilibriumTempK: number | null }): PickedPlanet {
  return { id: planet.id, name: planet.name, radiusEarth: planet.radiusEarth, equilibriumTempK: planet.equilibriumTempK };
}

function metricValue(data: CompareResult, metricKey: string, bodyId: string) {
  return data.metrics.find((metric) => metric.key === metricKey)?.values.find((value) => value.bodyId === bodyId)?.value ?? null;
}

export function ComparePage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const picked = useCompare();
  const includeEarth = searchParams.get("terra") !== "0";
  const includeJupiter = searchParams.get("jupiter") === "1";
  const [hidden, setHidden] = useState<Set<string>>(new Set());

  const ids = picked.map((planet) => planet.id);
  const idsKey = ids.join(",");

  useEffect(() => {
    const idsFromUrl = parseIds(searchParams.get("ids"));
    if (idsFromUrl.length && idsFromUrl.join(",") !== idsKey) {
      compareStore.replace(idsFromUrl.map((id) =>
        picked.find((planet) => planet.id === id)
        ?? { id, name: `${PLACEHOLDER_NAME_PREFIX}${id}`, radiusEarth: null, equilibriumTempK: null }));
    }
    document.title = "Comparar · ExoAtlas";
  }, []);

  useEffect(() => {
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      if (idsKey) next.set("ids", idsKey); else next.delete("ids");
      return next;
    }, { replace: true });
  }, [idsKey, setSearchParams]);

  const compareQuery = useQuery({
    queryKey: ["compare", idsKey, includeEarth, includeJupiter],
    queryFn: ({ signal }) => api.compare(ids, includeEarth, includeJupiter, signal),
    enabled: ids.length >= 2,
    placeholderData: keepPreviousData,
  });

  useEffect(() => {
    const data = compareQuery.data;
    if (!data || !picked.some((planet) => planet.name.startsWith(PLACEHOLDER_NAME_PREFIX))) return;
    compareStore.replace(picked.map((planet) => {
      const body = data.bodies.find((item) => item.id === String(planet.id));
      if (!body) return planet;
      return toPicked({
        id: planet.id,
        name: body.name,
        radiusEarth: metricValue(data, "radius", body.id),
        equilibriumTempK: metricValue(data, "equilibriumTemperature", body.id),
      });
    }));
  }, [compareQuery.data]);

  const toggleReference = (reference: "terra" | "jupiter", enabled: boolean) =>
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      if (reference === "terra") {
        if (enabled) next.delete("terra"); else next.set("terra", "0");
      } else if (enabled) {
        next.set("jupiter", "1");
      } else {
        next.delete("jupiter");
      }
      return next;
    }, { replace: true });

  const hasEnoughPlanets = ids.length >= 2;
  return (
    <section className="page compare">
      <header className="compare-head">
        <h1 className="display display--md">Comparar mundos</h1>
        <p className="lede">Escolha de 2 a {MAX_COMPARE} exoplanetas. Cada métrica é normalizada de 0 a 1 entre os corpos escolhidos; massa, período, órbita e fluxo usam escala logarítmica porque variam em ordens de grandeza.</p>
      </header>

      <div className="compare-picker panel">
        <ul className="picked">
          {picked.map((planet, position) => (
            <li key={planet.id} style={{ "--series-color": PLANET_COLORS[position] } as React.CSSProperties}>
              <Planet id={planet.id} tempK={planet.equilibriumTempK} radiusEarth={planet.radiusEarth} size={34} />
              <Link to={`/planeta/${planet.id}`}>{planet.name}</Link>
              <button className="dock-x" onClick={() => compareStore.remove(planet.id)} aria-label={`Tirar ${planet.name} da comparação`}>×</button>
            </li>
          ))}
          {picked.length < MAX_COMPARE && <li className="picked-add"><PlanetPicker exclude={ids} /></li>}
        </ul>
        <div className="refs">
          <label className="switch"><input type="checkbox" checked={includeEarth} onChange={(event) => toggleReference("terra", event.target.checked)} /><i aria-hidden="true" />Terra como referência</label>
          <label className="switch"><input type="checkbox" checked={includeJupiter} onChange={(event) => toggleReference("jupiter", event.target.checked)} /><i aria-hidden="true" />Júpiter como referência</label>
          {picked.length > 0 && <button className="link-btn" onClick={() => compareStore.clear()}>Limpar seleção</button>}
        </div>
      </div>

      {!hasEnoughPlanets && (
        <div className="panel state-panel">
          <h3>{ids.length === 0 ? "Nenhum planeta escolhido" : "Falta um planeta"}</h3>
          <p>Busque acima ou marque “Comparar” nos cartões do <Link to="/catalogo">catálogo</Link>. A comparação aparece com pelo menos dois.</p>
        </div>
      )}
      {hasEnoughPlanets && compareQuery.isError && <ErrorPanel error={compareQuery.error} onRetry={() => compareQuery.refetch()} />}
      {hasEnoughPlanets && compareQuery.isPending && <Loading label="Alinhando as órbitas" />}
      {hasEnoughPlanets && compareQuery.data && (
        <CompareView data={compareQuery.data} hidden={hidden} setHidden={setHidden} stale={compareQuery.isPlaceholderData} />
      )}
    </section>
  );
}

interface CompareViewProps {
  data: CompareResult;
  hidden: Set<string>;
  setHidden: (hidden: Set<string>) => void;
  stale: boolean;
}

function CompareView({ data, hidden, setHidden, stale }: CompareViewProps) {
  const series: Series[] = useMemo(() => {
    let planetIndex = 0;
    return data.bodies.map((body) => ({
      id: body.id,
      name: body.name,
      color: body.kind === "reference"
        ? REFERENCE_COLORS[body.id] ?? FALLBACK_REFERENCE_COLOR
        : PLANET_COLORS[planetIndex++ % PLANET_COLORS.length],
    }));
  }, [data]);

  const toggleSeries = (id: string) => {
    const next = new Set(hidden);
    if (next.has(id)) next.delete(id); else next.add(id);
    setHidden(next);
  };

  const largestRadius = Math.max(1, ...data.bodies.map((body) => metricValue(data, "radius", body.id) ?? 0));

  return (
    <div className={`compare-body ${stale ? "is-stale" : ""}`}>
      <div className="compare-top">
        <div className="panel radar-panel">
          <div className="legend" role="group" aria-label="Mostrar ou esconder corpos no gráfico">
            {series.map((item) => (
              <button key={item.id} aria-pressed={!hidden.has(item.id)} onClick={() => toggleSeries(item.id)} style={{ "--series-color": item.color } as React.CSSProperties}>
                <i aria-hidden="true" />{item.name}
              </button>
            ))}
          </div>
          <RadarChart data={data} series={series} hidden={hidden} />
        </div>
        <div className="panel sizes">
          <h2 className="display display--xs">Tamanhos em escala</h2>
          <div className="sizes-row">
            {data.bodies.map((body) => {
              const radiusEarth = metricValue(data, "radius", body.id);
              const tempK = metricValue(data, "equilibriumTemperature", body.id);
              const diameterPx = radiusEarth === null ? 0 : Math.max(5, (radiusEarth / largestRadius) * 150);
              return (
                <figure key={body.id}>
                  <div className="sizes-slot">
                    {radiusEarth === null ? <div className="lineup-unknown" style={{ width: 54, height: 54 }}>?</div>
                      : body.id === "earth" ? <div className="lineup-body lineup-earth" style={{ width: diameterPx, height: diameterPx }} />
                      : body.id === "jupiter" ? <div className="lineup-body lineup-jupiter" style={{ width: diameterPx, height: diameterPx }} />
                      : <Planet id={Number(body.id)} tempK={tempK} radiusEarth={radiusEarth} size={diameterPx} />}
                  </div>
                  <figcaption>{body.name}<small>{radiusEarth === null ? "raio desconhecido" : `${num(radiusEarth)} R⊕`}</small></figcaption>
                </figure>
              );
            })}
          </div>
        </div>
      </div>
      <MetricBars data={data} series={series} hidden={hidden} />
    </div>
  );
}

function PlanetPicker({ exclude }: { exclude: number[] }) {
  const [term, setTerm] = useState("");
  const [open, setOpen] = useState(false);
  const debouncedTerm = useDebounced(term.trim(), 250);
  const pickerQuery = useQuery({
    queryKey: ["picker", debouncedTerm],
    queryFn: ({ signal }) =>
      api.search(new URLSearchParams({ search: debouncedTerm, pageSize: "8", sortBy: "habitability", sortDir: "desc" }), signal),
    enabled: open,
  });
  const options = (pickerQuery.data?.items ?? []).filter((planet) => !exclude.includes(planet.id));

  return (
    <div className="picker" onBlur={(event) => { if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false); }}>
      <input
        value={term}
        onChange={(event) => { setTerm(event.target.value); setOpen(true); }}
        onFocus={() => setOpen(true)}
        placeholder="Adicionar planeta"
        aria-label="Buscar planeta para adicionar"
        role="combobox"
        aria-expanded={open}
        aria-controls="picker-list"
      />
      {open && (
        <ul id="picker-list" role="listbox" className="picker-list">
          {options.map((planet) => (
            <li key={planet.id} role="option" aria-selected="false">
              <button onClick={() => { compareStore.toggle(toPicked(planet)); setTerm(""); }}>
                <Planet id={planet.id} tempK={planet.equilibriumTempK} radiusEarth={planet.radiusEarth} size={20} />
                {planet.name}<small>{planet.hostStar}</small>
              </button>
            </li>
          ))}
          {pickerQuery.data && options.length === 0 && <li className="picker-empty">Nenhum planeta com esse nome</li>}
          {pickerQuery.isPending && <li className="picker-empty">Buscando…</li>}
        </ul>
      )}
    </div>
  );
}
