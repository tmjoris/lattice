import type { MatchSummary, Shot } from "../api";
import { mirror, shotRadius } from "../pitch";
import { Pitch } from "./Pitch";

/** Home shots attack the right-hand goal, away shots the left. Circle size is xG; filled means goal. */
export function ShotMapView({ shots, match }: { shots: Shot[]; match: MatchSummary }) {
  return (
    <Pitch label={`Shot map, ${match.home.name} v ${match.away.name}`}>
      {shots.map((s) => {
        const isHome = s.teamId === match.home.id;
        const [x, y] = isHome ? [s.x, s.y] : mirror(s.x, s.y);
        const goal = s.outcome === "Goal";
        return (
          <circle
            key={s.eventId}
            cx={x} cy={y} r={shotRadius(s.xg)}
            className={`shot ${isHome ? "home" : "away"} ${goal ? "goal" : ""}`}
          >
            <title>{`${s.minute}' ${s.playerName}: ${s.outcome}, xG ${s.xg.toFixed(2)}`}</title>
          </circle>
        );
      })}
    </Pitch>
  );
}
