import { Link } from "react-router";

export function NotFoundPage() {
  return (
    <section className="page narrow">
      <h1 className="display">Nada nesta órbita</h1>
      <p className="lede">Este endereço não leva a nenhum mundo catalogado.</p>
      <Link className="btn btn--accent" to="/catalogo">Abrir o catálogo</Link>
    </section>
  );
}
