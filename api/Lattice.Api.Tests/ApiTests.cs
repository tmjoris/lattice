using System.Net;
using System.Net.Http.Json;
using Lattice.Api.Contracts;
using Lattice.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lattice.Api.Tests;

/// <summary>
/// Starts the real API in memory, swaps PostgreSQL for EF's in-memory provider
/// and seeds a small, known dataset.
/// </summary>
public class LatticeApiFactory : WebApplicationFactory<Program>
{
    public const int Comp = 37, Season = 90, Home = 1, Away = 2, OtherTeam = 3;
    public const int Match1 = 100, Match2 = 101;
    public const int Striker = 9, Midfielder = 8, Defender = 4;

    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<LatticeDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<LatticeDbContext>>();
            services.AddDbContext<LatticeDbContext>(o => o.UseInMemoryDatabase(_databaseName));
        });
    }

    public void Seed()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LatticeDbContext>();
        if (db.Matches.Any()) return;

        db.Competitions.Add(new Competition { CompetitionId = Comp, SeasonId = Season, CompetitionName = "Test League", SeasonName = "2020/2021" });
        db.Teams.AddRange(
            new Team { TeamId = Home, TeamName = "Home FC" },
            new Team { TeamId = Away, TeamName = "Away FC" },
            new Team { TeamId = OtherTeam, TeamName = "Other FC" });
        db.Players.AddRange(
            new Player { PlayerId = Striker, PlayerName = "Sam Striker" },
            new Player { PlayerId = Midfielder, PlayerName = "Mo Midfield" },
            new Player { PlayerId = Defender, PlayerName = "Dee Fender" });
        db.Matches.AddRange(
            new Match { MatchId = Match1, CompetitionId = Comp, SeasonId = Season, MatchDate = new DateOnly(2020, 9, 5), HomeTeamId = Home, AwayTeamId = Away, HomeScore = 2, AwayScore = 1 },
            new Match { MatchId = Match2, CompetitionId = Comp, SeasonId = Season, MatchDate = new DateOnly(2020, 9, 12), HomeTeamId = Away, AwayTeamId = Home, HomeScore = 0, AwayScore = 0 });
        db.PlayerMatchStats.AddRange(
            new PlayerMatchStat { MatchId = Match1, PlayerId = Striker, TeamId = Home, PassesAttempted = 10, PassesCompleted = 8, ProgressivePasses = 2, Shots = 4, Goals = 2, Xg = 1.1 },
            new PlayerMatchStat { MatchId = Match1, PlayerId = Midfielder, TeamId = Home, PassesAttempted = 50, PassesCompleted = 45, ProgressivePasses = 6, Shots = 1, Goals = 0, Xg = 0.05 },
            new PlayerMatchStat { MatchId = Match2, PlayerId = Striker, TeamId = Home, PassesAttempted = 12, PassesCompleted = 9, ProgressivePasses = 1, Shots = 2, Goals = 0, Xg = 0.4 });
        db.PlayerPositions.AddRange(
            new PlayerPosition { MatchId = Match1, TeamId = Home, PlayerId = Defender, AvgX = 30, AvgY = 40, Touches = 40 },
            new PlayerPosition { MatchId = Match1, TeamId = Home, PlayerId = Midfielder, AvgX = 60, AvgY = 40, Touches = 70 },
            new PlayerPosition { MatchId = Match1, TeamId = Home, PlayerId = Striker, AvgX = 95, AvgY = 40, Touches = 25 });
        db.PassLinks.AddRange(
            new PassLink { MatchId = Match1, TeamId = Home, PasserId = Defender, RecipientId = Midfielder, Passes = 12 },
            new PassLink { MatchId = Match1, TeamId = Home, PasserId = Midfielder, RecipientId = Striker, Passes = 6 },
            new PassLink { MatchId = Match1, TeamId = Home, PasserId = Striker, RecipientId = Midfielder, Passes = 2 });
        db.SaveChanges();
    }
}

public class ApiTests : IClassFixture<LatticeApiFactory>
{
    private readonly HttpClient _client;

    public ApiTests(LatticeApiFactory factory)
    {
        factory.Seed();
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Lists_matches_newest_first_and_pages_them()
    {
        var all = await _client.GetFromJsonAsync<PagedResult<MatchSummaryDto>>("/api/matches");
        var second = await _client.GetFromJsonAsync<PagedResult<MatchSummaryDto>>("/api/matches?page=2&pageSize=1");

        Assert.Equal(new[] { LatticeApiFactory.Match2, LatticeApiFactory.Match1 }, all!.Items.Select(m => m.MatchId));
        Assert.Equal("Home FC", all.Items[1].Home.Name);
        Assert.Equal(LatticeApiFactory.Match1, Assert.Single(second!.Items).MatchId);
        Assert.Equal(2, second.TotalCount);
    }

    [Fact]
    public async Task Bad_input_is_a_400_with_problem_details()
    {
        string[] urls =
        [
            "/api/matches?page=0",
            "/api/matches?pageSize=500",
            $"/api/matches/{LatticeApiFactory.Match1}/pass-network",                // teamId missing
            $"/api/matches/{LatticeApiFactory.Match1}/pass-network?teamId=3",       // team didn't play
            $"/api/matches/{LatticeApiFactory.Match1}/pass-network?teamId=1&minPasses=0",
        ];

        foreach (var url in urls)
        {
            var response = await _client.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, url);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task Unknown_ids_are_404()
    {
        string[] urls =
        [
            "/api/matches/999", "/api/matches/999/players", "/api/matches/999/shots",
            "/api/matches/999/pass-network?teamId=1", "/api/players/999/season-stats",
        ];

        foreach (var url in urls)
            Assert.True((await _client.GetAsync(url)).StatusCode == HttpStatusCode.NotFound, url);
    }

    [Fact]
    public async Task Pass_network_applies_minimum_passes()
    {
        var network = await _client.GetFromJsonAsync<PassNetworkDto>(
            $"/api/matches/{LatticeApiFactory.Match1}/pass-network?teamId={LatticeApiFactory.Home}&minPasses=5");

        Assert.Equal(3, network!.Nodes.Count);
        Assert.Equal(new[] { 12, 6 }, network.Edges.Select(e => e.Passes));
    }

    [Fact]
    public async Task Season_stats_add_up_across_matches()
    {
        var stats = await _client.GetFromJsonAsync<PlayerSeasonStatsDto>(
            $"/api/players/{LatticeApiFactory.Striker}/season-stats?competitionId={LatticeApiFactory.Comp}&seasonId={LatticeApiFactory.Season}");

        Assert.Equal(2, stats!.Matches);
        Assert.Equal((22, 17, 6, 2), (stats.PassesAttempted, stats.PassesCompleted, stats.Shots, stats.Goals));
        Assert.Equal(77.3, stats.PassCompletionPct);   // 17 / 22, rounded to one decimal
        Assert.Equal(1.5, stats.Xg);
        Assert.Equal(0.5, stats.GoalsMinusXg);
    }
}
