import type { Habitability } from "../api/types";
import { fieldLabel, HAB } from "../lib/habitability";
import { num } from "../lib/format";

const COMPONENTS: { key: keyof Habitability; label: string; hint: string }[] = [
  { key: "temperatureComponent", label: "Temperatura", hint: "quão perto a temperatura de equilíbrio está da faixa da água líquida" },
  { key: "energyComponent", label: "Energia recebida", hint: "fluxo da estrela comparado ao que a Terra recebe" },
  { key: "sizeComponent", label: "Tamanho", hint: "raio e massa comparados aos da Terra" },
];

export function HabGauge({ h, disclaimer }: { h: Habitability; disclaimer: string }) {
  const meta = HAB[h.class];
  const score = h.score ?? 0;
  const R = 70, L = 2 * Math.PI * R;
  return (
    <div className="habgauge" style={{ "--hab": meta.color } as React.CSSProperties}>
      <div className="habgauge-ring">
        <svg viewBox="0 0 180 180" aria-hidden="true">
          <circle cx="90" cy="90" r={R} className="ring-track" />
          <circle cx="90" cy="90" r={R} className="ring-value" strokeDasharray={`${(score / 100) * L} ${L}`} transform="rotate(-90 90 90)" />
        </svg>
        <div className="habgauge-center">
          <b>{h.score === null ? "?" : num(h.score, 0)}</b>
          <span>{meta.label}</span>
        </div>
      </div>
      <div className="habgauge-parts">
        {COMPONENTS.map((c) => {
          const v = h[c.key] as number | null;
          return (
            <div key={c.key} className="hpart">
              <div className="hpart-head">
                <span>{c.label}</span>
                <b>{v === null ? "sem dados" : `${num(v * 100, 0)}%`}</b>
              </div>
              <div className="hpart-bar"><i style={{ width: `${(v ?? 0) * 100}%` }} /></div>
              <small>{c.hint}</small>
            </div>
          );
        })}
        {h.missingFields.length > 0 && (
          <p className="hmissing">Medições ausentes: {h.missingFields.map(fieldLabel).join(", ")}.</p>
        )}
        <p className="hdisclaimer">{disclaimer}</p>
      </div>
    </div>
  );
}
