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
  const planetQuery = useQuery({ queryKey: ["planet", id], queryFn: ({ signal }) => api.get(id, signal), enabled: Number.isInteger(id) });
  const planet = planetQuery.data;

  useEffect(() => { if (planet) document.title = `${planet.name} · ExoAtlas`; }, [planet]);

  if (!Number.isInteger(id) || (planetQuery.error instanceof ApiError && planetQuery.error.status === 404))
    return (
      <section className="page narrow">
        <h1 className="display display--md">Planeta não encontrado</h1>
        <p className="lede">Não existe exoplaneta com o id {rawId} no catálogo.</p>
        <Link className="btn btn--accent" to="/catalogo">Voltar ao catálogo</Link>
      </section>
    );
  if (planetQuery.isError) return <section className="page"><ErrorPanel error={planetQuery.error} onRetry={() => planetQuery.refetch()} /></section>;
  if (!planet) return <section className="page"><Loading label="Aproximando do planeta" /></section>;
  return <PlanetView planet={planet} />;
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

const JUPITER_RADIUS_EARTH = 11.21;
const LINEUP_MAX_PX = 220;

function PlanetView({ planet }: { planet: ExoplanetDetail }) {
  const measurements = planet.measurements;
  const star = planet.hostStar;
  const comparison = planet.comparison;
  const look = planetLook(planet.id, measurements.equilibriumTempK, measurements.radiusEarth, measurements.massEarth);
  const derived = new Set(measurements.derivedFields);
  const celsius = kelvinToCelsius(measurements.equilibriumTempK);
  const picked = { id: planet.id, name: planet.name, radiusEarth: measurements.radiusEarth, equilibriumTempK: measurements.equilibriumTempK };

  const largestRadius = Math.max(JUPITER_RADIUS_EARTH, measurements.radiusEarth ?? 0);
  const lineupSize = (radiusEarth: number) => Math.max(4, (radiusEarth / largestRadius) * LINEUP_MAX_PX);

  return (
    <article className="planet-page">
      <header className="phero">
        <div className="phero-visual" style={{ "--star": starColor(star.effectiveTempK) } as React.CSSProperties}>
          <div className="phero-starlight" aria-hidden="true" />
          <Planet id={planet.id} tempK={measurements.equilibriumTempK} radiusEarth={measurements.radiusEarth} massEarth={measurements.massEarth} size={340} spin className="phero-planet" />
        </div>
        <div className="phero-copy">
          <Link to="/catalogo" className="back">Catálogo</Link>
          <h1 className={`display display--lg ${planet.name.length > 9 ? "display--long" : ""}`}>{planet.name}</h1>
          <p className="lede">
            {look.kind} orbitando {star.name}
            {star.spectralType ? `, uma estrela ${star.spectralType}` : ""}, a {num(measurements.distanceLightYears)} anos-luz da Terra.
            {planet.discoveryYear && <> Descoberto em {planet.discoveryYear} por {methodLabel(planet.discoveryMethod).toLowerCase()}{planet.discoveryFacility ? ` (${planet.discoveryFacility})` : ""}.</>}
          </p>
          <div className="phero-actions">
            <HabBadge cls={planet.habitability.class} score={planet.habitability.score} />
            <CompareToggle planet={picked} />
          </div>
        </div>
      </header>

      <section className="page psection">
        <h2 className="display display--sm">Medições</h2>
        <dl className="stats">
          <Stat label="Raio" value={num(measurements.radiusEarth)} unit="R⊕" derived={derived.has("radius")} note={measurements.radiusEarth !== null ? `${ratio(comparison.radius.vsJupiter)} o de Júpiter` : "sem medição no arquivo"} />
          <Stat label="Massa" value={num(measurements.massEarth)} unit="M⊕" derived={derived.has("mass")} note={measurements.massEarth !== null ? `${ratio(comparison.mass.vsJupiter)} a de Júpiter` : "sem medição no arquivo"} />
          <Stat label="Temperatura de equilíbrio" value={num(measurements.equilibriumTempK, 0)} unit="K" derived={derived.has("equilibriumTemperature")} note={celsius !== null ? `cerca de ${num(celsius, 0)} °C` : undefined} />
          <Stat label="Fluxo estelar" value={num(measurements.insolationEarth)} unit="S⊕" derived={derived.has("insolation")} note="energia recebida, Terra = 1" />
          <Stat label="Período orbital" value={num(measurements.orbitalPeriodDays)} unit="dias" note={measurements.orbitalPeriodDays !== null ? `${ratio(comparison.orbitalPeriod.vsEarth)} o ano terrestre` : undefined} />
          <Stat label="Semi-eixo maior" value={num(measurements.semiMajorAxisAu)} unit="UA" derived={derived.has("semiMajorAxis")} note="distância média até a estrela" />
          <Stat label="Excentricidade" value={num(measurements.eccentricity)} note="0 é uma órbita circular" />
          <Stat label="Distância" value={num(measurements.distanceLightYears)} unit="al" note={`${num(measurements.distanceParsecs)} parsecs`} />
        </dl>
        {measurements.derivedFields.length > 0 && <p className="footnote">Valores estimados a partir de outras medições: {measurements.derivedFields.map(fieldLabel).join(", ")}.</p>}
      </section>

      <section className="page psection psection--split">
        <div>
          <h2 className="display display--sm">Habitabilidade</h2>
          <HabGauge habitability={planet.habitability} disclaimer={planet.habitabilityDisclaimer} />
        </div>
        <div>
          <h2 className="display display--sm">Sistema</h2>
          <OrbitDiagram id={planet.id} name={planet.name} semiMajorAxisAu={measurements.semiMajorAxisAu} periodDays={measurements.orbitalPeriodDays}
            luminositySun={star.luminositySun} starTempK={star.effectiveTempK} tempK={measurements.equilibriumTempK} radiusEarth={measurements.radiusEarth} />
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Ao lado da Terra e de Júpiter</h2>
        <div className="lineup" role="img" aria-label={`Tamanho de ${planet.name} comparado à Terra e a Júpiter`}>
          <figure>
            <div className="lineup-body lineup-earth" style={{ width: lineupSize(1), height: lineupSize(1) }} />
            <figcaption>Terra<small>1 R⊕</small></figcaption>
          </figure>
          <figure>
            {measurements.radiusEarth !== null
              ? <Planet id={planet.id} tempK={measurements.equilibriumTempK} radiusEarth={measurements.radiusEarth} size={lineupSize(measurements.radiusEarth)} />
              : <div className="lineup-unknown" style={{ width: 80, height: 80 }}>?</div>}
            <figcaption>{planet.name}<small>{measurements.radiusEarth !== null ? `${num(measurements.radiusEarth)} R⊕` : "raio desconhecido"}</small></figcaption>
          </figure>
          <figure>
            <div className="lineup-body lineup-jupiter" style={{ width: lineupSize(JUPITER_RADIUS_EARTH), height: lineupSize(JUPITER_RADIUS_EARTH) }} />
            <figcaption>Júpiter<small>11,2 R⊕</small></figcaption>
          </figure>
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Estrela hospedeira</h2>
        <div className="starcard" style={{ "--star": starColor(star.effectiveTempK) } as React.CSSProperties}>
          <div className="starcard-orb" aria-hidden="true" />
          <div>
            <h3>{star.name}</h3>
            <p className="pcard-sub">{star.spectralType ?? "Tipo espectral desconhecido"}{star.planetsInSystem ? `, ${star.planetsInSystem} ${star.planetsInSystem === 1 ? "planeta conhecido" : "planetas conhecidos"}` : ""}{star.starsInSystem && star.starsInSystem > 1 ? ` em sistema de ${star.starsInSystem} estrelas` : ""}</p>
            <dl className="stats stats--compact">
              <Stat label="Temperatura" value={num(star.effectiveTempK, 0)} unit="K" note="Sol ≈ 5.772 K" />
              <Stat label="Raio" value={num(star.radiusSun)} unit="R☉" />
              <Stat label="Massa" value={num(star.massSun)} unit="M☉" />
              <Stat label="Luminosidade" value={num(star.luminositySun)} unit="L☉" derived={derived.has("stellarLuminosity")} />
              <Stat label="Metalicidade" value={num(star.metallicity)} unit="dex" />
              <Stat label="Coordenadas" value={star.rightAscensionDeg !== null ? `${num(star.rightAscensionDeg)}°, ${num(star.declinationDeg)}°` : "—"} note="ascensão reta, declinação" />
            </dl>
          </div>
        </div>
      </section>

      <section className="page psection">
        <h2 className="display display--sm">Imagens da NASA</h2>
        <p className="footnote footnote--top">Nenhum exoplaneta foi fotografado em detalhe. Estas imagens mostram as missões e telescópios ligados a esta descoberta, além de ilustrações.</p>
        <MediaGallery media={planet.media} />
      </section>
    </article>
  );
}
