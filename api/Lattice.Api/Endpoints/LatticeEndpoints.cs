using System.Linq.Expressions;
using Lattice.Api.Contracts;
using Lattice.Api.Data;
using Lattice.Api.Infrastructure;
using Lattice.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Lattice.Api.Endpoints;

public static class LatticeEndpoints
{
    public const int DefaultMinPasses = 3;
    public const int MaxMinPasses = 50;

    public static IEndpointRouteBuilder MapLatticeEndpoints(this IEndpointRouteBuilder app)
    {
        // Every read below is cached; see Caching.AddLatticeCaching.
        var api = app.MapGroup("/api").CacheOutput(Caching.MatchDataPolicy);

        api.MapGet("/competitions", GetCompetitions).WithTags("Competitions");

        var matches = api.MapGroup("/matches").WithTags("Matches");
        matches.MapGet("/", ListMatches);
        matches.MapGet("/{matchId:int}", GetMatch);
        matches.MapGet("/{matchId:int}/players", GetMatchPlayers);
        matches.MapGet("/{matchId:int}/shots", GetMatchShots);
        matches.MapGet("/{matchId:int}/pass-network", GetPassNetwork);

        api.MapGet("/players/{playerId:int}/season-stats", GetPlayerSeasonStats).WithTags("Players");

        return app;
    }

    private static readonly Expression<Func<Match, MatchSummaryDto>> ToSummary = m => new MatchSummaryDto(
        m.MatchId, m.CompetitionId, m.SeasonId, m.MatchDate,
        new TeamRef(m.HomeTeamId, m.HomeTeam.TeamName),
        new TeamRef(m.AwayTeamId, m.AwayTeam.TeamName),
        m.HomeScore, m.AwayScore);

    private static async Task<Ok<List<CompetitionDto>>> GetCompetitions(LatticeDbContext db, CancellationToken ct)
    {
        var competitions = await db.Competitions
            .OrderBy(c => c.CompetitionName).ThenBy(c => c.SeasonName)
            .Select(c => new CompetitionDto(c.CompetitionId, c.SeasonId, c.CompetitionName, c.SeasonName))
            .ToListAsync(ct);
        return TypedResults.Ok(competitions);
    }

    private static async Task<Results<Ok<PagedResult<MatchSummaryDto>>, ValidationProblem>> ListMatches(
        LatticeDbContext db, int? competitionId, int? seasonId, int? teamId, int? page, int? pageSize,
        CancellationToken ct)
    {
        var (paging, errors) = PageRequest.Create(page, pageSize);
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var query = db.Matches.AsQueryable();
        if (competitionId is not null) query = query.Where(m => m.CompetitionId == competitionId);
        if (seasonId is not null) query = query.Where(m => m.SeasonId == seasonId);
        if (teamId is not null) query = query.Where(m => m.HomeTeamId == teamId || m.AwayTeamId == teamId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.MatchDate).ThenBy(m => m.MatchId)
            .Skip(paging.Skip).Take(paging.PageSize)
            .Select(ToSummary)
            .ToListAsync(ct);

        return TypedResults.Ok(new PagedResult<MatchSummaryDto>(items, paging.Page, paging.PageSize, total));
    }

    private static async Task<Results<Ok<MatchSummaryDto>, NotFound>> GetMatch(
        LatticeDbContext db, int matchId, CancellationToken ct)
    {
        var match = await db.Matches.Where(m => m.MatchId == matchId).Select(ToSummary).SingleOrDefaultAsync(ct);
        return match is null ? TypedResults.NotFound() : TypedResults.Ok(match);
    }

    private static async Task<Results<Ok<List<PlayerMatchStatsDto>>, NotFound>> GetMatchPlayers(
        LatticeDbContext db, int matchId, CancellationToken ct)
    {
        if (!await db.Matches.AnyAsync(m => m.MatchId == matchId, ct))
            return TypedResults.NotFound();

        var rows = await db.PlayerMatchStats
            .Where(s => s.MatchId == matchId)
            .Select(s => new { s, s.Player.PlayerName })
            .ToListAsync(ct);

        var players = rows
            .OrderBy(r => r.s.TeamId).ThenByDescending(r => r.s.Xg).ThenByDescending(r => r.s.PassesCompleted)
            .Select(r => new PlayerMatchStatsDto(
                r.s.PlayerId, r.PlayerName, r.s.TeamId,
                r.s.PassesAttempted, r.s.PassesCompleted, Rates.Percent(r.s.PassesCompleted, r.s.PassesAttempted),
                r.s.ProgressivePasses, r.s.Shots, r.s.Goals, Rates.Round(r.s.Xg)))
            .ToList();

        return TypedResults.Ok(players);
    }

    private static async Task<Results<Ok<List<ShotDto>>, NotFound>> GetMatchShots(
        LatticeDbContext db, int matchId, CancellationToken ct)
    {
        if (!await db.Matches.AnyAsync(m => m.MatchId == matchId, ct))
            return TypedResults.NotFound();

        var shots = await db.Shots
            .Where(s => s.MatchId == matchId)
            .OrderBy(s => s.Minute)
            .Select(s => new ShotDto(s.EventId, s.TeamId, s.PlayerId, s.Player.PlayerName,
                                     s.Minute, s.X, s.Y, s.Xg, s.Outcome))
            .ToListAsync(ct);

        return TypedResults.Ok(shots);
    }

    private static async Task<Results<Ok<PassNetworkDto>, NotFound, ValidationProblem>> GetPassNetwork(
        LatticeDbContext db, int matchId, int? teamId, int? minPasses, CancellationToken ct)
    {
        var min = minPasses ?? DefaultMinPasses;
        var errors = new Dictionary<string, string[]>();
        if (teamId is null)
            errors["teamId"] = ["teamId is required: a pass network belongs to one team."];
        if (min < 1 || min > MaxMinPasses)
            errors["minPasses"] = [$"minPasses must be between 1 and {MaxMinPasses}."];
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var match = await db.Matches.SingleOrDefaultAsync(m => m.MatchId == matchId, ct);
        if (match is null)
            return TypedResults.NotFound();
        if (teamId != match.HomeTeamId && teamId != match.AwayTeamId)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["teamId"] = [$"Team {teamId} did not play in match {matchId}."],
            });

        var nodes = await db.PlayerPositions
            .Where(p => p.MatchId == matchId && p.TeamId == teamId)
            .Select(p => new PassNetworkNode(p.PlayerId, p.Player.PlayerName, p.AvgX, p.AvgY, p.Touches))
            .ToListAsync(ct);

        var edges = await db.PassLinks
            .Where(l => l.MatchId == matchId && l.TeamId == teamId)
            .Select(l => new PassNetworkEdge(l.PasserId, l.RecipientId, l.Passes))
            .ToListAsync(ct);

        return TypedResults.Ok(PassNetworkBuilder.Build(matchId, teamId.Value, min, nodes, edges));
    }

    private static async Task<Results<Ok<PlayerSeasonStatsDto>, NotFound>> GetPlayerSeasonStats(
        LatticeDbContext db, int playerId, int? competitionId, int? seasonId, CancellationToken ct)
    {
        var player = await db.Players.SingleOrDefaultAsync(p => p.PlayerId == playerId, ct);
        if (player is null)
            return TypedResults.NotFound();

        var query = db.PlayerMatchStats.Where(s => s.PlayerId == playerId);
        if (competitionId is not null) query = query.Where(s => s.Match.CompetitionId == competitionId);
        if (seasonId is not null) query = query.Where(s => s.Match.SeasonId == seasonId);

        // One round trip: the database sums the rows and returns a single line,
        // rather than shipping every match row here to be added up.
        var totals = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Matches = g.Count(),
                Attempted = g.Sum(r => r.PassesAttempted),
                Completed = g.Sum(r => r.PassesCompleted),
                Progressive = g.Sum(r => r.ProgressivePasses),
                Shots = g.Sum(r => r.Shots),
                Goals = g.Sum(r => r.Goals),
                Xg = g.Sum(r => r.Xg),
            })
            .SingleOrDefaultAsync(ct);

        int matches = totals?.Matches ?? 0, attempted = totals?.Attempted ?? 0, completed = totals?.Completed ?? 0;
        int goals = totals?.Goals ?? 0;
        double xg = totals?.Xg ?? 0;

        return TypedResults.Ok(new PlayerSeasonStatsDto(
            player.PlayerId, player.PlayerName, matches,
            attempted, completed, Rates.Percent(completed, attempted),
            totals?.Progressive ?? 0, totals?.Shots ?? 0, goals,
            Rates.Round(xg), Rates.Round(goals - xg)));
    }
}
