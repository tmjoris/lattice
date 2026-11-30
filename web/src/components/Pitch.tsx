import type { ReactNode } from "react";
import { PITCH_LENGTH as L, PITCH_WIDTH as W } from "../pitch";

/** A football pitch in StatsBomb units (120 x 80). Children draw on top of it in the same units. */
export function Pitch({ children, label }: { children?: ReactNode; label: string }) {
  return (
    <svg className="pitch" viewBox={`-3 -3 ${L + 6} ${W + 6}`} role="img" aria-label={label}>
      <rect x={-3} y={-3} width={L + 6} height={W + 6} className="pitch-grass" />
      <g className="pitch-lines">
        <rect x={0} y={0} width={L} height={W} />
        <line x1={L / 2} y1={0} x2={L / 2} y2={W} />
        <circle cx={L / 2} cy={W / 2} r={10} />
        <circle cx={L / 2} cy={W / 2} r={0.4} className="spot" />
        {/* Penalty areas, six-yard boxes, spots and goals at both ends */}
        <rect x={0} y={18} width={18} height={44} />
        <rect x={L - 18} y={18} width={18} height={44} />
        <rect x={0} y={30} width={6} height={20} />
        <rect x={L - 6} y={30} width={6} height={20} />
        <circle cx={12} cy={W / 2} r={0.4} className="spot" />
        <circle cx={L - 12} cy={W / 2} r={0.4} className="spot" />
        <rect x={-2} y={36} width={2} height={8} />
        <rect x={L} y={36} width={2} height={8} />
      </g>
      {children}
    </svg>
  );
}
