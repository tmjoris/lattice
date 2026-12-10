namespace Lattice.Api.Infrastructure;

public static class Caching
{
    /// <summary>Tag on every cached response, so a reload can clear them all at once.</summary>
    public const string MatchDataTag = "match-data";

    public const string MatchDataPolicy = "MatchData";

    /// <summary>
    /// Match data never changes once the pipeline has loaded it, so responses are cached
    /// in memory for ten minutes, keyed by path and query string. A pass network for a
    /// popular match is then computed once rather than once per viewer.
    /// </summary>
    public static IServiceCollection AddLatticeCaching(this IServiceCollection services) =>
        services.AddOutputCache(cache =>
        {
            cache.AddPolicy(MatchDataPolicy, policy => policy
                .Expire(TimeSpan.FromMinutes(10))
                .SetVaryByQuery("*")
                .Tag(MatchDataTag));
        });
}
