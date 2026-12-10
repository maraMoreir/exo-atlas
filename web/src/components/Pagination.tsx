type PageEntry = number | "gap";

function visiblePages(page: number, totalPages: number): PageEntry[] {
  const pages = new Set<number>([1, totalPages, page - 1, page, page + 1]);
  if (page <= 3) [2, 3, 4].forEach((pageNumber) => pages.add(pageNumber));
  if (page >= totalPages - 2) [totalPages - 3, totalPages - 2, totalPages - 1].forEach((pageNumber) => pages.add(pageNumber));

  const sorted = [...pages].filter((pageNumber) => pageNumber >= 1 && pageNumber <= totalPages).sort((left, right) => left - right);
  const entries: PageEntry[] = [];
  sorted.forEach((pageNumber, position) => {
    if (position > 0 && pageNumber - sorted[position - 1] > 1) entries.push("gap");
    entries.push(pageNumber);
  });
  return entries;
}

export function Pagination({ page, totalPages, onPage }: { page: number; totalPages: number; onPage: (page: number) => void }) {
  if (totalPages <= 1) return null;
  return (
    <nav className="pager" aria-label="Paginação">
      <button className="pager-step" disabled={page <= 1} onClick={() => onPage(page - 1)}>Anterior</button>
      {visiblePages(page, totalPages).map((entry, position) => entry === "gap"
        ? <span key={`gap-${position}`} className="pager-gap" aria-hidden="true">…</span>
        : <button key={entry} className={entry === page ? "is-current" : ""} aria-current={entry === page ? "page" : undefined} onClick={() => onPage(entry)}>{entry}</button>)}
      <button className="pager-step" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>Próxima</button>
    </nav>
  );
}
