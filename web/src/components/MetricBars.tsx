import type { CompareMetric, CompareResult } from "../api/types";
import { num } from "../lib/format";
import type { Series } from "./RadarChart";

function MetricRow({ m, data, series, hidden }: { m: CompareMetric; data: CompareResult; series: Series[]; hidden: Set<string> }) {
  return (
    <section className="mbar">
      <header>
        <h3>{m.label}</h3>
        <span>{m.unit}{m.scale === "log" ? ", escala log" : ""}</span>
      </header>
      <ul>
        {m.values.map((v) => {
          if (hidden.has(v.bodyId)) return null;
          const s = series.find((x) => x.id === v.bodyId)!;
          const body = data.bodies.find((b) => b.id === v.bodyId)!;
          return (
            <li key={v.bodyId} style={{ "--c": s.color } as React.CSSProperties}>
              <span className="mbar-name">{body.name}</span>
              <span className="mbar-track">
                {v.normalized === null ? <em>sem dados</em> : <i style={{ width: `${Math.max(1.5, v.normalized * 100)}%` }} />}
              </span>
              <span className="mbar-val">
                {num(v.value)}
                {v.ratioToEarth !== null && body.id !== "earth" && <small>{num(v.ratioToEarth)}× Terra</small>}
              </span>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

export function MetricBars(props: { data: CompareResult; series: Series[]; hidden: Set<string> }) {
  return <div className="mbars">{props.data.metrics.map((m) => <MetricRow key={m.key} m={m} {...props} />)}</div>;
}
