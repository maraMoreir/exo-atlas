import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import type { CompareResult } from "../api/types";
import { MetricBars } from "../components/MetricBars";
import { Planet } from "../components/Planet";
import { RadarChart, type Series } from "../components/RadarChart";
import { ErrorPanel, Loading } from "../components/States";
import { compareStore, MAX_COMPARE, useCompare } from "../lib/compareStore";
import { num } from "../lib/format";
import { useDebounced } from "../lib/useDebounced";

const PLANET_COLORS = ["#ffb35c", "#a68bff", "#5ef2b5", "#ff7ab8"];
const REF_COLORS: Record<string, string> = { earth: "#7fd4ff", jupiter: "#d9b48a" };

function parseIds(v: string | null) {
  return (v ?? "").split(",").map(Number).filter((n) => Number.isInteger(n) && n > 0).slice(0, MAX_COMPARE);
}

export function ComparePage() {
  const [sp, setSp] = useSearchParams();
  const picked = useCompare();
  const includeEarth = sp.get("terra") !== "0";
  const includeJupiter = sp.get("jupiter") === "1";
  const [hidden, setHidden] = useState<Set<string>>(new Set());

  // A shared link (?ids=…) wins over the local selection once, on arrival.
  useEffect(() => {
    const fromUrl = parseIds(sp.get("ids"));
    if (fromUrl.length && fromUrl.join(",") !== picked.map((p) => p.id).join(","))
      compareStore.replace(fromUrl.map((id) => picked.find((p) => p.id === id) ?? { id, name: `#${id}`, radiusEarth: null, equilibriumTempK: null }));
    document.title = "Comparar · ExoAtlas";
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const ids = picked.map((p) => p.id);
  useEffect(() => {
    setSp((prev) => {
      const n = new URLSearchParams(prev);
      if (ids.length) n.set("ids", ids.join(",")); else n.delete("ids");
      return n;
    }, { replace: true });
  }, [ids.join(",")]); // eslint-disable-line react-hooks/exhaustive-deps

  const q = useQuery({
    queryKey: ["compare", ids.join(","), includeEarth, includeJupiter],
    queryFn: ({ signal }) => api.compare(ids, includeEarth, includeJupiter, signal),
    enabled: ids.length >= 2,
    placeholderData: keepPreviousData,
  });

  // fill in names/radius/temp for ids that came from a shared link
  useEffect(() => {
    if (!q.data) return;
    const metric = (key: string, id: string) => q.data!.metrics.find((m) => m.key === key)?.values.find((v) => v.bodyId === id)?.value ?? null;
    if (picked.some((p) => p.name.startsWith("#")))
      compareStore.replace(picked.map((p) => {
        const b = q.data!.bodies.find((x) => x.id === String(p.id));
        return b ? { id: p.id, name: b.name, radiusEarth: metric("radius", b.id), equilibriumTempK: metric("equilibriumTemperature", b.id) } : p;
      }));
  }, [q.data]); // eslint-disable-line react-hooks/exhaustive-deps

  const toggleRef = (key: "terra" | "jupiter", on: boolean) =>
    setSp((prev) => {
      const n = new URLSearchParams(prev);
      if (key === "terra") (on ? n.delete("terra") : n.set("terra", "0"));
      else (on ? n.set("jupiter", "1") : n.delete("jupiter"));
      return n;
    }, { replace: true });

  return (
    <section className="page compare">
      <header className="compare-head">
        <h1 className="display display--md">Comparar mundos</h1>
        <p className="lede">Escolha de 2 a {MAX_COMPARE} exoplanetas. Cada métrica é normalizada de 0 a 1 entre os corpos escolhidos; massa, período, órbita e fluxo usam escala logarítmica porque variam em ordens de grandeza.</p>
      </header>

      <div className="compare-picker panel">
        <ul className="picked">
          {picked.map((p, i) => (
            <li key={p.id} style={{ "--c": PLANET_COLORS[i] } as React.CSSProperties}>
              <Planet id={p.id} tempK={p.equilibriumTempK} radiusEarth={p.radiusEarth} size={34} />
              <Link to={`/planeta/${p.id}`}>{p.name}</Link>
              <button className="dock-x" onClick={() => compareStore.remove(p.id)} aria-label={`Tirar ${p.name} da comparação`}>×</button>
            </li>
          ))}
          {picked.length < MAX_COMPARE && <li className="picked-add"><PlanetPicker exclude={ids} /></li>}
        </ul>
        <div className="refs">
          <label className="switch"><input type="checkbox" checked={includeEarth} onChange={(e) => toggleRef("terra", e.target.checked)} /><i aria-hidden="true" />Terra como referência</label>
          <label className="switch"><input type="checkbox" checked={includeJupiter} onChange={(e) => toggleRef("jupiter", e.target.checked)} /><i aria-hidden="true" />Júpiter como referência</label>
          {picked.length > 0 && <button className="link-btn" onClick={() => compareStore.clear()}>Limpar seleção</button>}
        </div>
      </div>

      {ids.length < 2 && (
        <div className="panel state-panel">
          <h3>{ids.length === 0 ? "Nenhum planeta escolhido" : "Falta um planeta"}</h3>
          <p>Busque acima ou marque “Comparar” nos cartões do <Link to="/catalogo">catálogo</Link>. A comparação aparece com pelo menos dois.</p>
        </div>
      )}
      {ids.length >= 2 && q.isError && <ErrorPanel error={q.error} onRetry={() => q.refetch()} />}
      {ids.length >= 2 && q.isPending && <Loading label="Alinhando as órbitas" />}
      {ids.length >= 2 && q.data && <CompareView data={q.data} hidden={hidden} setHidden={setHidden} stale={q.isPlaceholderData} />}
    </section>
  );
}

function CompareView({ data, hidden, setHidden, stale }: { data: CompareResult; hidden: Set<string>; setHidden: (s: Set<string>) => void; stale: boolean }) {
  const series: Series[] = useMemo(() => {
    let k = 0;
    return data.bodies.map((b) => ({ id: b.id, name: b.name, color: b.kind === "reference" ? REF_COLORS[b.id] ?? "#ccc" : PLANET_COLORS[k++ % PLANET_COLORS.length] }));
  }, [data]);
  const toggle = (id: string) => {
    const n = new Set(hidden);
    if (n.has(id)) n.delete(id); else n.add(id);
    setHidden(n);
  };
  const radius = data.metrics.find((m) => m.key === "radius");
  const temp = data.metrics.find((m) => m.key === "equilibriumTemperature");
  const maxR = Math.max(1, ...(radius?.values.map((v) => v.value ?? 0) ?? [1]));

  return (
    <div className={`compare-body ${stale ? "is-stale" : ""}`}>
      <div className="compare-top">
        <div className="panel radar-panel">
          <div className="legend" role="group" aria-label="Mostrar ou esconder corpos no gráfico">
            {series.map((s) => (
              <button key={s.id} aria-pressed={!hidden.has(s.id)} onClick={() => toggle(s.id)} style={{ "--c": s.color } as React.CSSProperties}>
                <i aria-hidden="true" />{s.name}
              </button>
            ))}
          </div>
          <RadarChart data={data} series={series} hidden={hidden} />
        </div>
        <div className="panel sizes">
          <h2 className="display display--xs">Tamanhos em escala</h2>
          <div className="sizes-row">
            {data.bodies.map((b) => {
              const r = radius?.values.find((v) => v.bodyId === b.id)?.value ?? null;
              const t = temp?.values.find((v) => v.bodyId === b.id)?.value ?? null;
              const px = r === null ? 0 : Math.max(5, (r / maxR) * 150);
              return (
                <figure key={b.id}>
                  <div className="sizes-slot">
                    {r === null ? <div className="lineup-unknown" style={{ width: 54, height: 54 }}>?</div>
                      : b.id === "earth" ? <div className="lineup-body lineup-earth" style={{ width: px, height: px }} />
                      : b.id === "jupiter" ? <div className="lineup-body lineup-jupiter" style={{ width: px, height: px }} />
                      : <Planet id={Number(b.id)} tempK={t} radiusEarth={r} size={px} />}
                  </div>
                  <figcaption>{b.name}<small>{r === null ? "raio desconhecido" : `${num(r)} R⊕`}</small></figcaption>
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
  const debounced = useDebounced(term.trim(), 250);
  const q = useQuery({
    queryKey: ["picker", debounced],
    queryFn: ({ signal }) => api.search(new URLSearchParams({ search: debounced, pageSize: "8", sortBy: "habitability", sortDir: "desc" }), signal),
    enabled: open,
  });
  const items = (q.data?.items ?? []).filter((p) => !exclude.includes(p.id));
  return (
    <div className="picker" onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) setOpen(false); }}>
      <input
        value={term}
        onChange={(e) => { setTerm(e.target.value); setOpen(true); }}
        onFocus={() => setOpen(true)}
        placeholder="Adicionar planeta"
        aria-label="Buscar planeta para adicionar"
        role="combobox"
        aria-expanded={open}
        aria-controls="picker-list"
      />
      {open && (
        <ul id="picker-list" role="listbox" className="picker-list">
          {items.map((p) => (
            <li key={p.id} role="option" aria-selected="false">
              <button onClick={() => { compareStore.toggle({ id: p.id, name: p.name, radiusEarth: p.radiusEarth, equilibriumTempK: p.equilibriumTempK }); setTerm(""); }}>
                <Planet id={p.id} tempK={p.equilibriumTempK} radiusEarth={p.radiusEarth} size={20} />
                {p.name}<small>{p.hostStar}</small>
              </button>
            </li>
          ))}
          {q.data && items.length === 0 && <li className="picker-empty">Nenhum planeta com esse nome</li>}
          {q.isPending && <li className="picker-empty">Buscando…</li>}
        </ul>
      )}
    </div>
  );
}
