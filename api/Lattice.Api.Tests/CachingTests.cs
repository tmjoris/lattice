using System.Net.Http.Json;
using Lattice.Api.Contracts;

namespace Lattice.Api.Tests;

public class CachingTests : IClassFixture<LatticeApiFactory>
{
    private readonly HttpClient _client;

    public CachingTests(LatticeApiFactory factory)
    {
        factory.Seed();
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task A_repeated_read_is_served_from_the_cache()
    {
        var url = $"/api/matches/{LatticeApiFactory.Match1}/pass-network?teamId={LatticeApiFactory.Home}&minPasses=5";

        var first = await _client.GetAsync(url);
        var second = await _client.GetAsync(url);

        Assert.False(first.Headers.Contains("Age"));
        Assert.True(second.Headers.Contains("Age"));   // only a cached response carries Age
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_different_query_string_is_a_different_cache_entry()
    {
        var page1 = await _client.GetFromJsonAsync<PagedResult<MatchSummaryDto>>("/api/matches?page=1&pageSize=1");
        var page2 = await _client.GetFromJsonAsync<PagedResult<MatchSummaryDto>>("/api/matches?page=2&pageSize=1");

        Assert.NotEqual(page1!.Items[0].MatchId, page2!.Items[0].MatchId);
    }
}
