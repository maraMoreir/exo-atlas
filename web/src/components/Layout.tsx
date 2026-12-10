import { Link, NavLink, Outlet, ScrollRestoration, useLocation } from "react-router";
import { Starfield } from "./Starfield";
import { CompareDock } from "./CompareDock";

export function Layout() {
  const { pathname } = useLocation();
  return (
    <>
      <Starfield />
      <a className="skip" href="#conteudo">Pular para o conteúdo</a>
      <header className={`topbar ${pathname === "/" ? "topbar--over" : ""}`}>
        <Link to="/" className="brand" aria-label="ExoAtlas, início">
          <span className="brand-mark" aria-hidden="true" />
          ExoAtlas
        </Link>
        <nav aria-label="Principal">
          <NavLink to="/catalogo">Catálogo</NavLink>
          <NavLink to="/comparar">Comparar</NavLink>
        </nav>
      </header>
      <main id="conteudo">
        <Outlet />
      </main>
      <CompareDock />
      <footer className="footer">
        Dados do NASA Exoplanet Archive e imagens da NASA Image and Video Library. O índice de habitabilidade é
        heurístico e educacional.
      </footer>
      <ScrollRestoration />
    </>
  );
}
