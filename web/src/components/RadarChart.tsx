import type { CompareResult } from "../api/types";

export interface Series { id: string; name: string; color: string }

const VIEW_SIZE = 460;
const CENTER = VIEW_SIZE / 2;
const RADIUS = 160;
const GRID_LEVELS = [0.25, 0.5, 0.75, 1];
const LABEL_DISTANCE = 1.17;

export function RadarChart({ data, series, hidden }: { data: CompareResult; series: Series[]; hidden: Set<string> }) {
  const metricCount = data.metrics.length;
  const angleOf = (metricIndex: number) => -Math.PI / 2 + (metricIndex / metricCount) * Math.PI * 2;
  const pointAt = (metricIndex: number, value: number) =>
    [CENTER + Math.cos(angleOf(metricIndex)) * RADIUS * value, CENTER + Math.sin(angleOf(metricIndex)) * RADIUS * value] as const;
  const describeValue = (value: number | null) => (value === null ? "sem dados" : `${Math.round(value * 100)}%`);

  return (
    <svg className="radar" viewBox={`0 0 ${VIEW_SIZE} ${VIEW_SIZE}`} role="img" aria-label="Gráfico radar com as métricas normalizadas de cada corpo">
      {GRID_LEVELS.map((level) => (
        <polygon key={level} className="radar-grid" points={data.metrics.map((_metric, metricIndex) => pointAt(metricIndex, level).join(",")).join(" ")} />
      ))}
      {data.metrics.map((metric, metricIndex) => {
        const [axisX, axisY] = pointAt(metricIndex, 1);
        const [labelX, labelY] = pointAt(metricIndex, LABEL_DISTANCE);
        const anchor = Math.abs(labelX - CENTER) < 8 ? "middle" : labelX > CENTER ? "start" : "end";
        return (
          <g key={metric.key}>
            <line className="radar-axis" x1={CENTER} y1={CENTER} x2={axisX} y2={axisY} />
            <text className="radar-label" x={labelX} y={labelY} textAnchor={anchor} dominantBaseline="middle">
              {metric.label}{metric.scale === "log" ? " (log)" : ""}
            </text>
          </g>
        );
      })}
      {data.bodies.map((body, bodyIndex) => {
        if (hidden.has(body.id)) return null;
        const bodySeries = series.find((item) => item.id === body.id)!;
        const values = data.matrix.map((row) => row[bodyIndex]);
        const points = values.map((value, metricIndex) => pointAt(metricIndex, value ?? 0));
        return (
          <g key={body.id} className="radar-series" style={{ "--series-color": bodySeries.color } as React.CSSProperties}>
            <polygon points={points.map((point) => point.join(",")).join(" ")} />
            {points.map(([pointX, pointY], metricIndex) => (
              <circle key={metricIndex} cx={pointX} cy={pointY} r={4} className={values[metricIndex] === null ? "is-null" : ""}>
                <title>{`${body.name}, ${data.metrics[metricIndex].label}: ${describeValue(values[metricIndex])}`}</title>
              </circle>
            ))}
          </g>
        );
      })}
    </svg>
  );
}
