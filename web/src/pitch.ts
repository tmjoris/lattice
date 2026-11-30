// Drawing helpers. The SVG uses StatsBomb's own coordinates (120 x 80, y downwards),
// so data points need no conversion: one SVG unit is one pitch unit.

export const PITCH_LENGTH = 120;
export const PITCH_WIDTH = 80;

/** StatsBomb records every team attacking left to right. Flip a point so it attacks right to left. */
export function mirror(x: number, y: number): [number, number] {
  return [PITCH_LENGTH - x, PITCH_WIDTH - y];
}

/** Line thickness for a pass network edge, scaled against the strongest link. */
export function edgeWidth(passes: number, maxPasses: number): number {
  if (maxPasses <= 0) return 0.3;
  return 0.3 + 1.7 * (passes / maxPasses);
}

/** Node radius, scaled by area (not radius) so twice the touches looks twice as big. */
export function nodeRadius(touches: number, maxTouches: number): number {
  if (maxTouches <= 0) return 1.5;
  return 1.5 + 2.5 * Math.sqrt(touches / maxTouches);
}

/** Shot circle radius from xG (0-1), again scaled by area. */
export function shotRadius(xg: number): number {
  const clamped = Math.min(Math.max(xg, 0), 1);
  return 0.6 + 3 * Math.sqrt(clamped);
}

/** "Ellen White" -> "E. White". Single names are left alone. */
export function shortName(fullName: string): string {
  const parts = fullName.trim().split(/\s+/);
  if (parts.length < 2) return fullName.trim();
  return `${parts[0][0]}. ${parts[parts.length - 1]}`;
}
