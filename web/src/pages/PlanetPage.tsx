import { useEffect } from "react";
import { Link, useParams } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { api, ApiError } from "../api/client";
import type { ExoplanetDetail } from "../api/types";
import { CompareToggle } from "../components/CompareToggle";
import { HabBadge } from "../components/HabBadge";
import { HabGauge } from "../components/HabGauge";
import { MediaGallery } from "../components/MediaGallery";
import { OrbitDiagram } from "../components/OrbitDiagram";
import { Planet } from "../components/Planet";
import { ErrorPanel, Loading } from "../components/States";
import { kelvinToCelsius, num, ratio } from "../lib/format";
import { methodLabel } from "../lib/filters";
import { fieldLabel } from "../lib/habitability";
import { planetLook } from "../lib/planetLook";
import { starColor } from "../lib/star";

export function PlanetPage() {
  const rawId = useParams().id;
  const id = Number(rawId);
  const q = useQuery({ queryKey: ["planet", id], queryFn: ({ signal }) => api.get(id, signal), enabled: Number.isInteger(id) });

  useEffect(() => { if (q.data) document.title = `${q.data.name} · ExoAtlas`; }, [q.data]);

  if (!Number.isInteger(id) || (q.error instanceof ApiError && q.error.status === 404))
    return (
      <section className="page narrow">
        <h1 className="display display--md">Planeta não encontrado</h1>
        <p className="lede">Não existe exoplaneta com o id {rawId} no catálogo.</p>
        <Link className="btn btn--accent" to="/catalogo">Voltar ao catálogo</Link>
      </section>
    );
  if (q.isError) return <section className="page"><ErrorPanel error={q.error} onRetry={() => q.refetch()} /></section>;
  if (!q.data) return <section className="page"><Loading label="Aproximando do planeta" /></section>;
  return <PlanetView p={q.data} />;
}

function Stat({ label, value, unit, note, derived }: { label: string; value: string; unit?: string; note?: string; derived?: boolean }) {
  return (
    <div className="stat">
      <dt>{label}{derived && <span className="derived" title="Calculado a partir de outras medições">estimado</span>}</dt>
      <dd>{value}{unit && value !== "—" && <small> {unit}</small>}</dd>
      {note && <p>{note}</p>}
    </div>
  );
}

function PlanetView({ p }: { p: ExoplanetDetail }) {
  const m = p.measurements;
  const s = p.hostStar;
  const look = planetLook(p.id, m.equilibriumTempK, m.radiusEarth, m.massEarth);
  const d = new Set(m.derivedFields);
  const celsius = kelvinToCelsius(m.equilibriumTempK);
  const picked = { id: p.id, name: p.name, radiusEarth: m.radiusEarth, equilibriumTempK: m.equilibriumTempK };

  // scale bodies linearly by radius against Jupiter (11.2 R⊕) for the size line-up
  const big = Math.max(11.21, m.radiusEarth ?? 0);
  const px = (r: number) => Math.max(4, (r / big) * 220);

  return (
    <article className="planet-page">
      <header className="phero">
        <div className="phero-visual" style={{ "--star": starColor(s.effectiveTempK) } as React.CSSProperties}>
          <div className="phero-starlight" aria-hidden="true" />
          <Planet id={p.id} tempK={m.equilibriumTempK} radiusEarth={m.radiusEarth} massEarth={m.massEarth} size={340} spin className="phero-planet" />
        </div>
        <div className="phero-copy">
          <Link to="/catalogo" className="back">Catálogo</Link>
          <h1 className={`display display--lg ${p.name.length > 9 ? "display--long" : ""}`}>{p.name}</h1>
          <p className="lede">
            {look.kind} orbitando {s.name}
            {s.spectralType ? `, uma estrela ${s.spectralType}` : ""}, a {num(m.distanceLightYears)} anos-luz da Terra.
            {p.discoveryYear && <> Descoberto em {p.discoveryYear} por {methodLabel(p.discoveryMethod).toLowerCase()}{p.discoveryFacility ? ` (${p.discoveryFacility})` : ""}.</>}
          </p>
          <div className="phero-actions">
            <HabBadge cls={p.habitability.class} score={p.habitability.score} />
            <CompareToggle planet={picked} />
          </div>
        </div>
      </header>

      <section className="page psection">
        <h2 className="display display--sm">Medições</h2>
        <dl className="stats">
          <Stat label="Raio" value={num(m.radiusEarth)} unit="R⊕" derived={d.has("radius")} note={m.radiusEarth !== null ? `${ratio(p.comparison.radius.vsJupiter)} o de Júpiter` : "sem medição no arquivo"} />
          <Stat label="Massa" value={num(m.massEarth)} unit="M⊕" derived={d.has("mass")} note={m.massEarth !== null ? `${ratio(p.comparison.mass.vsJupiter)} a de Júpiter` : "sem medição no arquivo"} />
          <Stat label="Temperatura de equilíbrio" value={num(m.equilibriumTempK, 0)} unit="K" derived={d.has("equilibriumTemperature")} note={celsius !== null ? `cerca de ${num(celsius, 0)} °C` : undefined} />
          <Stat label="Fluxo estelar" value={num(m.insolationEarth)} unit="S⊕" derived={d.has("insolation")} note="energia recebida, Terra = 1" />
          <Stat label="Período orbital" value={num(m.orbitalPeriodDays)} unit="dias" note={m.orbitalPeriodDays !== null ? `${ratio(p.comparison.orbitalPeriod.vsEarth)} o ano terrestre` : undefined} />
          <Stat label="Semi-eixo maior" value={num(m.semiMajorAxisAu)} unit="UA" derived={d.has("semiMajorAxis")} note="distância média até a estrela" />
          <Stat label="Excentricidade" value={num(m.eccentricity)} note="0 é uma órbita circular" />
          <Stat label="Distância" value={num(m.distanceLightYears)} unit="al" note={`${num(m.distanceParsecs)} parsecs`} />
        </dl>
        {m.derivedFields.length > 0 && <p className="footnote">Valores estimados a partir de outras medições: {m.derivedFields.map(fieldLabel).join(", ")}.</p>}
      </section>

      <section className="page psection psection--split">
        <div>
          <h2 className="display display--sm">Habitabilidade</h2>
          <HabGauge h={p.habitability} disclaimer={p.habitabilityDisclaimer} />
        </div>
        <div>
          <h2 className="display display--sm">Sistema</h2>
          <OrbitDiagram id={p.id} name={p.name} semiMajorAxisAu={m.semiMajorAxisAu} periodDays={m.orbitalPeriodDays}
            luminositySun={s.luminositySun} teff={s.effectiveTempK} tempK={m.equilibriumTempK} radiusEarth={m.radiusEarth} />
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Ao lado da Terra e de Júpiter</h2>
        <div className="lineup" role="img" aria-label={`Tamanho de ${p.name} comparado à Terra e a Júpiter`}>
          <figure>
            <div className="lineup-body lineup-earth" style={{ width: px(1), height: px(1) }} />
            <figcaption>Terra<small>1 R⊕</small></figcaption>
          </figure>
          <figure>
            {m.radiusEarth !== null
              ? <Planet id={p.id} tempK={m.equilibriumTempK} radiusEarth={m.radiusEarth} size={px(m.radiusEarth)} />
              : <div className="lineup-unknown" style={{ width: 80, height: 80 }}>?</div>}
            <figcaption>{p.name}<small>{m.radiusEarth !== null ? `${num(m.radiusEarth)} R⊕` : "raio desconhecido"}</small></figcaption>
          </figure>
          <figure>
            <div className="lineup-body lineup-jupiter" style={{ width: px(11.21), height: px(11.21) }} />
            <figcaption>Júpiter<small>11,2 R⊕</small></figcaption>
          </figure>
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Estrela hospedeira</h2>
        <div className="starcard" style={{ "--star": starColor(s.effectiveTempK) } as React.CSSProperties}>
          <div className="starcard-orb" aria-hidden="true" />
          <div>
            <h3>{s.name}</h3>
            <p className="pcard-sub">{s.spectralType ?? "Tipo espectral desconhecido"}{s.planetsInSystem ? `, ${s.planetsInSystem} ${s.planetsInSystem === 1 ? "planeta conhecido" : "planetas conhecidos"}` : ""}{s.starsInSystem && s.starsInSystem > 1 ? ` em sistema de ${s.starsInSystem} estrelas` : ""}</p>
            <dl className="stats stats--compact">
              <Stat label="Temperatura" value={num(s.effectiveTempK, 0)} unit="K" note="Sol ≈ 5.772 K" />
              <Stat label="Raio" value={num(s.radiusSun)} unit="R☉" />
              <Stat label="Massa" value={num(s.massSun)} unit="M☉" />
              <Stat label="Luminosidade" value={num(s.luminositySun)} unit="L☉" derived={d.has("stellarLuminosity")} />
              <Stat label="Metalicidade" value={num(s.metallicity)} unit="dex" />
              <Stat label="Coordenadas" value={s.rightAscensionDeg !== null ? `${num(s.rightAscensionDeg)}°, ${num(s.declinationDeg)}°` : "—"} note="ascensão reta, declinação" />
            </dl>
          </div>
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Imagens da NASA</h2>
        <p className="footnote footnote--top">Nenhum exoplaneta foi fotografado em detalhe. Estas imagens mostram as missões e telescópios ligados a esta descoberta, além de ilustrações.</p>
        <MediaGallery media={p.media} />
      </section>
    </article>
  );
}
