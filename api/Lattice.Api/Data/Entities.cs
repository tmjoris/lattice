namespace Lattice.Api.Data;

// These classes mirror db/schema.sql. The Python pipeline owns the schema and
// writes the data; the API only reads it, so there are no EF migrations here.

public class Competition
{
    public int CompetitionId { get; set; }
    public int SeasonId { get; set; }
    public string CompetitionName { get; set; } = "";
    public string SeasonName { get; set; } = "";
}

public class Team
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";
}

public class Player
{
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = "";
}

public class Match
{
    public int MatchId { get; set; }
    public int CompetitionId { get; set; }
    public int SeasonId { get; set; }
    public DateOnly MatchDate { get; set; }
    public int HomeTeamId { get; set; }
    public int AwayTeamId { get; set; }
    public int HomeScore { get; set; }
    public int AwayScore { get; set; }

    public Team HomeTeam { get; set; } = null!;
    public Team AwayTeam { get; set; } = null!;
}

public class PlayerMatchStat
{
    public int MatchId { get; set; }
    public int PlayerId { get; set; }
    public int TeamId { get; set; }
    public int PassesAttempted { get; set; }
    public int PassesCompleted { get; set; }
    public int ProgressivePasses { get; set; }
    public int Shots { get; set; }
    public int Goals { get; set; }
    public double Xg { get; set; }

    public Match Match { get; set; } = null!;
    public Player Player { get; set; } = null!;
}

public class ShotEvent
{
    public Guid EventId { get; set; }
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public int PlayerId { get; set; }
    public int Minute { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Xg { get; set; }
    public string Outcome { get; set; } = "";

    public Player Player { get; set; } = null!;
}

public class PassLink
{
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public int PasserId { get; set; }
    public int RecipientId { get; set; }
    public int Passes { get; set; }
}

public class PlayerPosition
{
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public int PlayerId { get; set; }
    public double AvgX { get; set; }
    public double AvgY { get; set; }
    public int Touches { get; set; }

    public Player Player { get; set; } = null!;
}
