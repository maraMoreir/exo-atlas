import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import { BlackHole } from "../components/BlackHole";
import { PlanetCard } from "../components/PlanetCard";
import { ErrorPanel } from "../components/States";
import { num } from "../lib/format";

const ROUTES = [
  { to: "/catalogo?habitability=High", label: "Habitabilidade alta" },
  { to: "/catalogo?sortBy=distance&sortDir=asc", label: "Os mais próximos" },
  { to: "/catalogo?minRadius=0.8&maxRadius=1.25&sortBy=habitability", label: "Do tamanho da Terra" },
  { to: "/catalogo?minRadius=8&sortBy=radius&sortDir=desc", label: "Gigantes gasosos" },
  { to: "/catalogo?discoveryMethod=Imaging", label: "Vistos em imagem direta" },
  { to: "/catalogo?minTemp=1500&sortBy=temperature&sortDir=desc", label: "Mundos incandescentes" },
];

export function HomePage() {
  const navigate = useNavigate();
  const [term, setTerm] = useState("");
  const total = useQuery({
    queryKey: ["search", "total"],
    queryFn: ({ signal }) => api.search(new URLSearchParams({ pageSize: "1" }), signal),
  });
  const top = useQuery({
    queryKey: ["search", "top"],
    queryFn: ({ signal }) => api.search(new URLSearchParams({ pageSize: "6", sortBy: "habitability", sortDir: "desc" }), signal),
  });

  useEffect(() => { document.title = "ExoAtlas · Atlas de exoplanetas"; }, []);

  const submit = (e: FormEvent) => {
    e.preventDefault();
    navigate(term.trim() ? `/catalogo?search=${encodeURIComponent(term.trim())}` : "/catalogo");
  };

  return (
    <>
      <section className="hero">
        <BlackHole />
        <div className="hero-copy">
          <p className="hero-count" aria-live="polite">
            {total.data ? <><b>{num(total.data.totalCount, 0)}</b> mundos confirmados fora do Sistema Solar</> : "Mundos confirmados fora do Sistema Solar"}
          </p>
          <h1 className="hero-title">
            <span>O atlas</span>
            <span>dos mundos</span>
            <span>além do Sol</span>
          </h1>
          <p className="hero-lede">
            Explore cada exoplaneta catalogado pela NASA, filtre por tamanho, temperatura e distância, e compare
            qualquer um deles com a Terra.
          </p>
          <form className="hero-search" onSubmit={submit} role="search">
            <input
              value={term}
              onChange={(e) => setTerm(e.target.value)}
              placeholder="Nome do planeta ou da estrela"
              aria-label="Buscar planeta ou estrela"
            />
            <button className="btn btn--accent" type="submit">Explorar</button>
          </form>
          <nav className="hero-routes" aria-label="Atalhos do catálogo">
            {ROUTES.map((r) => <Link key={r.to} to={r.to}>{r.label}</Link>)}
          </nav>
        </div>
        <p className="hero-caption">Buraco negro de Schwarzschild simulado em tempo real: a luz do disco de acreção é curvada pela gravidade.</p>
      </section>

      <section className="page featured">
        <header className="section-head">
          <h2 className="display display--sm">Os candidatos mais promissores</h2>
          <Link to="/catalogo?sortBy=habitability&sortDir=desc" className="link-btn">Ver o ranking completo</Link>
        </header>
        {top.isError && <ErrorPanel error={top.error} onRetry={() => top.refetch()} />}
        <div className="pgrid">
          {top.data?.items.map((p) => <PlanetCard key={p.id} p={p} />)}
          {top.isPending && Array.from({ length: 6 }, (_, i) => <div key={i} className="pcard pcard--ghost" aria-hidden="true" />)}
        </div>
      </section>
    </>
  );
}
