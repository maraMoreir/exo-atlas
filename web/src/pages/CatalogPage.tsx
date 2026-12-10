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

const PAGE_SIZES = ["12", "24", "48", "96"];

export function CatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [filtersOpen, setFiltersOpen] = useState(false);
  const apiParams = toApiParams(searchParams);
  const searchQuery = useQuery({
    queryKey: ["search", apiParams.toString()],
    queryFn: ({ signal }) => api.search(apiParams, signal),
    placeholderData: keepPreviousData,
  });

  const view = searchParams.get("view") === "tabela" ? "tabela" : "cards";
  const sortBy = searchParams.get("sortBy") ?? DEFAULT_SORT;
  const sortDir = searchParams.get("sortDir") ?? DEFAULT_DIR;
  const pageSize = searchParams.get("pageSize") ?? String(DEFAULT_PAGE_SIZE);
  const activeFilters = FILTER_KEYS.filter((key) => searchParams.get(key)).length;

  const patchParams = (changes: Record<string, string | null>, resetPage = true) =>
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous);
      for (const [key, value] of Object.entries(changes)) {
        if (value === null) next.delete(key); else next.set(key, value);
      }
      if (resetPage) next.delete("page");
      return next;
    });

  useEffect(() => {
    document.title = "Catálogo · ExoAtlas";
  }, []);
  useEffect(() => {
    document.body.style.overflow = filtersOpen ? "hidden" : "";
    return () => { document.body.style.overflow = ""; };
  }, [filtersOpen]);

  const data = searchQuery.data;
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
              <select value={sortBy} onChange={(event) => patchParams({ sortBy: event.target.value })}>
                {SORTS.map((sort) => <option key={sort.value} value={sort.value}>{sort.label}</option>)}
              </select>
            </label>
            <button
              className="btn btn--ghost dir-btn"
              onClick={() => patchParams({ sortDir: sortDir === "asc" ? "desc" : "asc" })}
              aria-label={sortDir === "asc" ? "Ordem crescente; trocar para decrescente" : "Ordem decrescente; trocar para crescente"}
            >
              <svg viewBox="0 0 24 24" aria-hidden="true" className={sortDir === "asc" ? "flip" : ""}><path d="M12 5v14M6 13l6 6 6-6" /></svg>
              {sortDir === "asc" ? "Crescente" : "Decrescente"}
            </button>
            <label className="select">
              <span>Por página</span>
              <select value={pageSize} onChange={(event) => patchParams({ pageSize: event.target.value })}>
                {PAGE_SIZES.map((size) => <option key={size}>{size}</option>)}
              </select>
            </label>
            <div className="seg" role="group" aria-label="Visualização">
              <button aria-pressed={view === "cards"} onClick={() => patchParams({ view: null }, false)}>Cartões</button>
              <button aria-pressed={view === "tabela"} onClick={() => patchParams({ view: "tabela" }, false)}>Tabela</button>
            </div>
          </div>

          {searchQuery.isError && <ErrorPanel error={searchQuery.error} onRetry={() => searchQuery.refetch()} />}
          {searchQuery.isPending && <Loading label="Varrendo o catálogo" />}
          {data && data.items.length === 0 && (
            <div className="panel state-panel">
              <h3>Nenhum mundo com esses critérios</h3>
              <p>Filtros de faixa ignoram planetas sem a medição. Afrouxe uma faixa ou tire um filtro para ver mais resultados.</p>
              <button className="btn btn--ghost" onClick={() => patchParams(Object.fromEntries(FILTER_KEYS.map((key) => [key, null])))}>Limpar filtros</button>
            </div>
          )}
          {data && data.items.length > 0 && (
            <div className={searchQuery.isPlaceholderData ? "is-stale" : ""}>
              {view === "cards"
                ? <div className="pgrid">{data.items.map((planet) => <PlanetCard key={planet.id} planet={planet} />)}</div>
                : <PlanetTable items={data.items} />}
              <Pagination
                page={data.page}
                totalPages={data.totalPages}
                onPage={(page) => { patchParams({ page: String(page) }, false); window.scrollTo({ top: 0, behavior: "smooth" }); }}
              />
            </div>
          )}
        </div>
      </div>
    </section>
  );
}
