import type { PassNetwork } from "../api";
import { edgeWidth, nodeRadius, shortName } from "../pitch";
import { Pitch } from "./Pitch";

export function PassNetworkView({ network, teamName }: { network: PassNetwork; teamName: string }) {
  const byId = new Map(network.nodes.map((n) => [n.playerId, n]));
  const maxPasses = Math.max(0, ...network.edges.map((e) => e.passes));
  const maxTouches = Math.max(0, ...network.nodes.map((n) => n.touches));

  return (
    <Pitch label={`Pass network for ${teamName}`}>
      <g className="network-edges">
        {network.edges.map((e) => {
          const from = byId.get(e.passerId)!;
          const to = byId.get(e.recipientId)!;
          return (
            <line
              key={`${e.passerId}-${e.recipientId}`}
              x1={from.x} y1={from.y} x2={to.x} y2={to.y}
              strokeWidth={edgeWidth(e.passes, maxPasses)}
              strokeOpacity={0.25 + 0.65 * (e.passes / maxPasses)}
            >
              <title>{`${from.playerName} → ${to.playerName}: ${e.passes} passes`}</title>
            </line>
          );
        })}
      </g>
      <g className="network-nodes">
        {network.nodes.map((n) => (
          <g key={n.playerId}>
            <circle cx={n.x} cy={n.y} r={nodeRadius(n.touches, maxTouches)}>
              <title>{`${n.playerName}: ${n.touches} touches in passing`}</title>
            </circle>
            <text x={n.x} y={n.y + nodeRadius(n.touches, maxTouches) + 2.6}>{shortName(n.playerName)}</text>
          </g>
        ))}
      </g>
    </Pitch>
  );
}
