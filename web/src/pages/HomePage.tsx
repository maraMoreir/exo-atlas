import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import { BlackHole } from "../components/BlackHole";
import { PlanetCard } from "../components/PlanetCard";
import { ErrorPanel } from "../components/States";
import { num } from "../lib/format";

const SHORTCUTS = [
  { to: "/catalogo?habitability=High", label: "Habitabilidade alta" },
  { to: "/catalogo?sortBy=distance&sortDir=asc", label: "Os mais próximos" },
  { to: "/catalogo?minRadius=0.8&maxRadius=1.25&sortBy=habitability", label: "Do tamanho da Terra" },
  { to: "/catalogo?minRadius=8&sortBy=radius&sortDir=desc", label: "Gigantes gasosos" },
  { to: "/catalogo?discoveryMethod=Imaging", label: "Vistos em imagem direta" },
  { to: "/catalogo?minTemp=1500&sortBy=temperature&sortDir=desc", label: "Mundos incandescentes" },
];

const GHOST_CARDS = [0, 1, 2, 3, 4, 5];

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

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const search = term.trim();
    navigate(search ? `/catalogo?search=${encodeURIComponent(search)}` : "/catalogo");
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
              onChange={(event) => setTerm(event.target.value)}
              placeholder="Nome do planeta ou da estrela"
              aria-label="Buscar planeta ou estrela"
            />
            <button className="btn btn--accent" type="submit">Explorar</button>
          </form>
          <nav className="hero-routes" aria-label="Atalhos do catálogo">
            {SHORTCUTS.map((shortcut) => <Link key={shortcut.to} to={shortcut.to}>{shortcut.label}</Link>)}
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
          {top.data?.items.map((planet) => <PlanetCard key={planet.id} planet={planet} />)}
          {top.isPending && GHOST_CARDS.map((ghost) => <div key={ghost} className="pcard pcard--ghost" aria-hidden="true" />)}
        </div>
      </section>
    </>
  );
}
