export function Pagination({ page, totalPages, onPage }: { page: number; totalPages: number; onPage: (p: number) => void }) {
  if (totalPages <= 1) return null;
  const pages = new Set<number>([1, totalPages, page - 1, page, page + 1]);
  if (page <= 3) [2, 3, 4].forEach((p) => pages.add(p));
  if (page >= totalPages - 2) [totalPages - 3, totalPages - 2, totalPages - 1].forEach((p) => pages.add(p));
  const list = [...pages].filter((p) => p >= 1 && p <= totalPages).sort((a, b) => a - b);
  const out: (number | "gap")[] = [];
  list.forEach((p, i) => { if (i && p - list[i - 1] > 1) out.push("gap"); out.push(p); });
  return (
    <nav className="pager" aria-label="Paginação">
      <button className="pager-step" disabled={page <= 1} onClick={() => onPage(page - 1)}>Anterior</button>
      {out.map((p, i) => p === "gap"
        ? <span key={`g${i}`} className="pager-gap" aria-hidden="true">…</span>
        : <button key={p} className={p === page ? "is-current" : ""} aria-current={p === page ? "page" : undefined} onClick={() => onPage(p)}>{p}</button>)}
      <button className="pager-step" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>Próxima</button>
    </nav>
  );
}
