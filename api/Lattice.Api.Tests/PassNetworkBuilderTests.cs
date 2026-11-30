using Lattice.Api.Contracts;
using Lattice.Api.Services;

namespace Lattice.Api.Tests;

public class PassNetworkBuilderTests
{
    [Fact]
    public void Keeps_strong_links_between_placed_players_strongest_first()
    {
        var network = PassNetworkBuilder.Build(1, 10, minPasses: 3,
            [new(1, "Keeper", 5, 40, 30), new(4, "Defender", 30, 30, 60), new(8, "Midfielder", 60, 40, 80)],
            [
                new(1, 4, 2),    // below the minimum: dropped
                new(4, 8, 3),
                new(8, 4, 7),
                new(4, 99, 9),   // player 99 has no position: dropped
            ]);

        Assert.Equal(new PassNetworkEdge[] { new(8, 4, 7), new(4, 8, 3) }, network.Edges);
        Assert.Equal(new[] { 8, 4, 1 }, network.Nodes.Select(n => n.PlayerId));   // most touches first
    }
}
