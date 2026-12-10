import type { HabitabilityClass } from "../api/types";
import { HAB } from "../lib/habitability";
import { num } from "../lib/format";

export function HabBadge({ cls, score }: { cls: HabitabilityClass; score?: number | null }) {
  const meta = HAB[cls];
  return (
    <span className="hab-badge" style={{ "--hab": meta.color } as React.CSSProperties} title={meta.hint}>
      <i aria-hidden="true" />
      {meta.label}
      {score !== null && score !== undefined && <b>{num(score, 0)}</b>}
    </span>
  );
}
