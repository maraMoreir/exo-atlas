import type { HabitabilityClass } from "../api/types";
import { HAB } from "../lib/habitability";
import { num } from "../lib/format";

export function HabBadge({ cls, score }: { cls: HabitabilityClass; score?: number | null }) {
  const h = HAB[cls];
  return (
    <span className="hab-badge" style={{ "--hab": h.color } as React.CSSProperties} title={h.hint}>
      <i aria-hidden="true" />
      {h.label}
      {score !== null && score !== undefined && <b>{num(score, 0)}</b>}
    </span>
  );
}
