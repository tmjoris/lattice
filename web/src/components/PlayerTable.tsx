import type { PlayerMatchStats } from "../api";

export function PlayerTable({ players }: { players: PlayerMatchStats[] }) {
  return (
    <table className="players">
      <thead>
        <tr>
          <th>Player</th>
          <th title="Completed / attempted">Passes</th>
          <th>Pass %</th>
          <th title="Completed passes that end at least 25% closer to goal">Prog.</th>
          <th>Shots</th>
          <th>Goals</th>
          <th>xG</th>
        </tr>
      </thead>
      <tbody>
        {players.map((p) => (
          <tr key={p.playerId}>
            <td>{p.playerName}</td>
            <td>{p.passesCompleted}/{p.passesAttempted}</td>
            <td>{p.passCompletionPct === null ? "–" : `${p.passCompletionPct}%`}</td>
            <td>{p.progressivePasses}</td>
            <td>{p.shots}</td>
            <td>{p.goals}</td>
            <td>{p.xg.toFixed(2)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
