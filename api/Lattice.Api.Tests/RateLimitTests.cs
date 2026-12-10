using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace Lattice.Api.Tests;

public class StrictLimitFactory : LatticeApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimiting:PermitPerMinute", "3");
    }
}

public class RateLimitTests : IClassFixture<StrictLimitFactory>
{
    private readonly HttpClient _client;

    public RateLimitTests(StrictLimitFactory factory)
    {
        factory.Seed();
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Past_the_limit_a_client_gets_429_with_Retry_After_but_health_still_answers()
    {
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            statuses.Add((await _client.GetAsync("/api/competitions")).StatusCode);

        var limited = await _client.GetAsync("/api/competitions");

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.InRange(int.Parse(limited.Headers.GetValues("Retry-After").Single()), 1, 60);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);
    }
}
