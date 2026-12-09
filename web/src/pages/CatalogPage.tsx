import { useEffect, useState } from "react";
import { useSearchParams } from "react-router";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import { FilterPanel, SearchBox } from "../components/FilterPanel";
import { Pagination } from "../components/Pagination";
import { PlanetCard } from "../components/PlanetCard";
import { PlanetTable } from "../components/PlanetTable";
import { ErrorPanel, Loading } from "../components/States";
import { DEFAULT_DIR, DEFAULT_PAGE_SIZE, DEFAULT_SORT, FILTER_KEYS, SORTS, toApiParams } from "../lib/filters";
import { num } from "../lib/format";

export function CatalogPage() {
  const [sp, setSp] = useSearchParams();
  const [filtersOpen, setFiltersOpen] = useState(false);
  const apiParams = toApiParams(sp);
  const key = apiParams.toString();
  const q = useQuery({
    queryKey: ["search", key],
    queryFn: ({ signal }) => api.search(apiParams, signal),
    placeholderData: keepPreviousData,
  });

  const view = sp.get("view") === "tabela" ? "tabela" : "cards";
  const sortBy = sp.get("sortBy") ?? DEFAULT_SORT;
  const sortDir = sp.get("sortDir") ?? DEFAULT_DIR;
  const pageSize = sp.get("pageSize") ?? String(DEFAULT_PAGE_SIZE);
  const activeFilters = FILTER_KEYS.filter((k) => sp.get(k)).length;

  const patch = (changes: Record<string, string | null>, resetPage = true) =>
    setSp((prev) => {
      const n = new URLSearchParams(prev);
      for (const [k, v] of Object.entries(changes)) v === null ? n.delete(k) : n.set(k, v);
      if (resetPage) n.delete("page");
      return n;
    });

  useEffect(() => {
    document.title = "Catálogo · ExoAtlas";
  }, []);
  useEffect(() => {
    document.body.style.overflow = filtersOpen ? "hidden" : "";
    return () => { document.body.style.overflow = ""; };
  }, [filtersOpen]);

  const data = q.data;
  return (
    <section className="page catalog">
      <header className="catalog-head">
        <div>
          <h1 className="display display--md">Catálogo</h1>
          <p className="lede" aria-live="polite">
            {data ? (
              <>
                <b>{num(data.totalCount, 0)}</b> {data.totalCount === 1 ? "mundo encontrado" : "mundos encontrados"}
                {activeFilters > 0 ? " com os filtros atuais" : " no arquivo da NASA"}
              </>
            ) : " "}
          </p>
        </div>
        <SearchBox />
      </header>

      <div className="catalog-grid">
        <aside className={`catalog-filters ${filtersOpen ? "is-open" : ""}`} aria-label="Filtros">
          <FilterPanel onClose={filtersOpen ? () => setFiltersOpen(false) : undefined} />
        </aside>

        <div className="catalog-results">
          <div className="toolbar">
            <button className="btn btn--ghost toolbar-filters" onClick={() => setFiltersOpen(true)}>
              Filtros{activeFilters ? ` (${activeFilters})` : ""}
            </button>
            <label className="select">
              <span>Ordenar por</span>
              <select value={sortBy} onChange={(e) => patch({ sortBy: e.target.value })}>
                {SORTS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
              </select>
            </label>
            <button
              className="btn btn--ghost dir-btn"
              onClick={() => patch({ sortDir: sortDir === "asc" ? "desc" : "asc" })}
              aria-label={sortDir === "asc" ? "Ordem crescente; trocar para decrescente" : "Ordem decrescente; trocar para crescente"}
            >
              <svg viewBox="0 0 24 24" aria-hidden="true" className={sortDir === "asc" ? "flip" : ""}><path d="M12 5v14M6 13l6 6 6-6" /></svg>
              {sortDir === "asc" ? "Crescente" : "Decrescente"}
            </button>
            <label className="select">
              <span>Por página</span>
              <select value={pageSize} onChange={(e) => patch({ pageSize: e.target.value })}>
                {["12", "24", "48", "96"].map((s) => <option key={s}>{s}</option>)}
              </select>
            </label>
            <div className="seg" role="group" aria-label="Visualização">
              <button aria-pressed={view === "cards"} onClick={() => patch({ view: null }, false)}>Cartões</button>
              <button aria-pressed={view === "tabela"} onClick={() => patch({ view: "tabela" }, false)}>Tabela</button>
            </div>
          </div>

          {q.isError && <ErrorPanel error={q.error} onRetry={() => q.refetch()} />}
          {q.isPending && <Loading label="Varrendo o catálogo" />}
          {data && data.items.length === 0 && (
            <div className="panel state-panel">
              <h3>Nenhum mundo com esses critérios</h3>
              <p>Filtros de faixa ignoram planetas sem a medição. Afrouxe uma faixa ou tire um filtro para ver mais resultados.</p>
              <button className="btn btn--ghost" onClick={() => patch(Object.fromEntries(FILTER_KEYS.map((k) => [k, null])))}>Limpar filtros</button>
            </div>
          )}
          {data && data.items.length > 0 && (
            <div className={q.isPlaceholderData ? "is-stale" : ""}>
              {view === "cards"
                ? <div className="pgrid">{data.items.map((p) => <PlanetCard key={p.id} p={p} />)}</div>
                : <PlanetTable items={data.items} />}
              <Pagination
                page={data.page}
                totalPages={data.totalPages}
                onPage={(p) => { patch({ page: String(p) }, false); window.scrollTo({ top: 0, behavior: "smooth" }); }}
              />
            </div>
          )}
        </div>
      </div>
    </section>
  );
}
