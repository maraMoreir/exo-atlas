import type { CompareMetric, CompareResult } from "../api/types";
import { num } from "../lib/format";
import type { Series } from "./RadarChart";

interface ChartProps { data: CompareResult; series: Series[]; hidden: Set<string> }

function MetricRow({ metric, data, series, hidden }: ChartProps & { metric: CompareMetric }) {
  return (
    <section className="mbar">
      <header>
        <h3>{metric.label}</h3>
        <span>{metric.unit}{metric.scale === "log" ? ", escala log" : ""}</span>
      </header>
      <ul>
        {metric.values.map((value) => {
          if (hidden.has(value.bodyId)) return null;
          const bodySeries = series.find((item) => item.id === value.bodyId)!;
          const body = data.bodies.find((item) => item.id === value.bodyId)!;
          return (
            <li key={value.bodyId} style={{ "--series-color": bodySeries.color } as React.CSSProperties}>
              <span className="mbar-name">{body.name}</span>
              <span className="mbar-track">
                {value.normalized === null ? <em>sem dados</em> : <i style={{ width: `${Math.max(1.5, value.normalized * 100)}%` }} />}
              </span>
              <span className="mbar-val">
                {num(value.value)}
                {value.ratioToEarth !== null && body.id !== "earth" && <small>{num(value.ratioToEarth)}× Terra</small>}
              </span>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

export function MetricBars(props: ChartProps) {
  return <div className="mbars">{props.data.metrics.map((metric) => <MetricRow key={metric.key} metric={metric} {...props} />)}</div>;
}
