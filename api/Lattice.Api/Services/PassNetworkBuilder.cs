using Lattice.Api.Contracts;

namespace Lattice.Api.Services;

/// <summary>
/// Turns stored nodes and edges into the pass network the client draws.
/// Pure logic with no database access, so it is unit tested directly.
/// </summary>
public static class PassNetworkBuilder
{
    public static PassNetworkDto Build(
        int matchId, int teamId, int minPasses,
        IEnumerable<PassNetworkNode> nodes, IEnumerable<PassNetworkEdge> edges)
    {
        var nodeList = nodes.OrderByDescending(n => n.Touches).ThenBy(n => n.PlayerId).ToList();
        var known = nodeList.Select(n => n.PlayerId).ToHashSet();

        // Drop weak links so the picture shows the team's main passing patterns,
        // and any link whose players we can't place on the pitch.
        var edgeList = edges
            .Where(e => e.Passes >= minPasses && known.Contains(e.PasserId) && known.Contains(e.RecipientId))
            .OrderByDescending(e => e.Passes)
            .ThenBy(e => e.PasserId)
            .ThenBy(e => e.RecipientId)
            .ToList();

        return new PassNetworkDto(matchId, teamId, minPasses, nodeList, edgeList);
    }
}
