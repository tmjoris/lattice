namespace Lattice.Api.Contracts;

// What the API returns. Kept separate from the database entities so the
// tables can change without breaking API clients, and the other way round.

public record CompetitionDto(int CompetitionId, int SeasonId, string CompetitionName, string SeasonName);

public record TeamRef(int Id, string Name);

public record MatchSummaryDto(
    int MatchId, int CompetitionId, int SeasonId, DateOnly Date,
    TeamRef Home, TeamRef Away, int HomeScore, int AwayScore);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record PlayerMatchStatsDto(
    int PlayerId, string PlayerName, int TeamId,
    int PassesAttempted, int PassesCompleted, double? PassCompletionPct,
    int ProgressivePasses, int Shots, int Goals, double Xg);

public record ShotDto(
    Guid EventId, int TeamId, int PlayerId, string PlayerName,
    int Minute, double X, double Y, double Xg, string Outcome);

public record PassNetworkNode(int PlayerId, string PlayerName, double X, double Y, int Touches);

public record PassNetworkEdge(int PasserId, int RecipientId, int Passes);

public record PassNetworkDto(
    int MatchId, int TeamId, int MinPasses,
    IReadOnlyList<PassNetworkNode> Nodes, IReadOnlyList<PassNetworkEdge> Edges);

public record PlayerSeasonStatsDto(
    int PlayerId, string PlayerName, int Matches,
    int PassesAttempted, int PassesCompleted, double? PassCompletionPct,
    int ProgressivePasses, int Shots, int Goals, double Xg, double GoalsMinusXg);
