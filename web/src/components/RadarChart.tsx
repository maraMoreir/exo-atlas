import type { CompareResult } from "../api/types";

export interface Series { id: string; name: string; color: string }

/** Radar of the API's normalized matrix (0–1 per metric). Unknown values sit at the centre with a hollow marker. */
export function RadarChart({ data, series, hidden }: { data: CompareResult; series: Series[]; hidden: Set<string> }) {
  const S = 460, C = S / 2, R = 160;
  const n = data.metrics.length;
  const angle = (i: number) => -Math.PI / 2 + (i / n) * Math.PI * 2;
  const pt = (i: number, v: number) => [C + Math.cos(angle(i)) * R * v, C + Math.sin(angle(i)) * R * v] as const;

  return (
    <svg className="radar" viewBox={`0 0 ${S} ${S}`} role="img" aria-label="Gráfico radar com as métricas normalizadas de cada corpo">
      {[0.25, 0.5, 0.75, 1].map((g) => (
        <polygon key={g} className="radar-grid" points={data.metrics.map((_, i) => pt(i, g).join(",")).join(" ")} />
      ))}
      {data.metrics.map((m, i) => {
        const [x, y] = pt(i, 1);
        const [lx, ly] = pt(i, 1.17);
        const anchor = Math.abs(lx - C) < 8 ? "middle" : lx > C ? "start" : "end";
        return (
          <g key={m.key}>
            <line className="radar-axis" x1={C} y1={C} x2={x} y2={y} />
            <text className="radar-label" x={lx} y={ly} textAnchor={anchor} dominantBaseline="middle">
              {m.label}{m.scale === "log" ? " (log)" : ""}
            </text>
          </g>
        );
      })}
      {data.bodies.map((b, bi) => {
        const s = series.find((x) => x.id === b.id)!;
        if (hidden.has(b.id)) return null;
        const pts = data.matrix.map((row, mi) => pt(mi, row[bi] ?? 0));
        return (
          <g key={b.id} className="radar-series" style={{ "--c": s.color } as React.CSSProperties}>
            <polygon points={pts.map((p) => p.join(",")).join(" ")} />
            {pts.map(([x, y], mi) => (
              <circle key={mi} cx={x} cy={y} r={4} className={data.matrix[mi][bi] === null ? "is-null" : ""}>
                <title>{`${b.name}, ${data.metrics[mi].label}: ${data.matrix[mi][bi] === null ? "sem dados" : Math.round((data.matrix[mi][bi] ?? 0) * 100) + "%"}`}</title>
              </circle>
            ))}
          </g>
        );
      })}
    </svg>
  );
}
