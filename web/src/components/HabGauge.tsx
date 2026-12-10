import type { Habitability } from "../api/types";
import { fieldLabel, HAB } from "../lib/habitability";
import { num } from "../lib/format";

type ComponentKey = "temperatureComponent" | "insolationComponent" | "sizeComponent";

const COMPONENTS: { key: ComponentKey; label: string; hint: string }[] = [
  { key: "temperatureComponent", label: "Temperatura", hint: "quão perto a temperatura de equilíbrio está da faixa da água líquida" },
  { key: "insolationComponent", label: "Energia recebida", hint: "fluxo da estrela comparado ao que a Terra recebe" },
  { key: "sizeComponent", label: "Tamanho", hint: "raio e massa comparados aos da Terra" },
];

const RING_RADIUS = 70;
const RING_LENGTH = 2 * Math.PI * RING_RADIUS;

export function HabGauge({ habitability, disclaimer }: { habitability: Habitability; disclaimer: string }) {
  const meta = HAB[habitability.class];
  const score = habitability.score ?? 0;
  return (
    <div className="habgauge" style={{ "--hab": meta.color } as React.CSSProperties}>
      <div className="habgauge-ring">
        <svg viewBox="0 0 180 180" aria-hidden="true">
          <circle cx="90" cy="90" r={RING_RADIUS} className="ring-track" />
          <circle cx="90" cy="90" r={RING_RADIUS} className="ring-value" strokeDasharray={`${(score / 100) * RING_LENGTH} ${RING_LENGTH}`} transform="rotate(-90 90 90)" />
        </svg>
        <div className="habgauge-center">
          <b>{habitability.score === null ? "?" : num(habitability.score, 0)}</b>
          <span>{meta.label}</span>
        </div>
      </div>
      <div className="habgauge-parts">
        {COMPONENTS.map((component) => {
          const value = habitability[component.key];
          return (
            <div key={component.key} className="hpart">
              <div className="hpart-head">
                <span>{component.label}</span>
                <b>{value === null ? "sem dados" : `${num(value * 100, 0)}%`}</b>
              </div>
              <div className="hpart-bar"><i style={{ width: `${(value ?? 0) * 100}%` }} /></div>
              <small>{component.hint}</small>
            </div>
          );
        })}
        {habitability.missingFields.length > 0 && (
          <p className="hmissing">Medições ausentes: {habitability.missingFields.map(fieldLabel).join(", ")}.</p>
        )}
        <p className="hdisclaimer">{disclaimer}</p>
      </div>
    </div>
  );
}
