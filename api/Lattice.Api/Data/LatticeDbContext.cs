using Microsoft.EntityFrameworkCore;

namespace Lattice.Api.Data;

public class LatticeDbContext(DbContextOptions<LatticeDbContext> options) : DbContext(options)
{
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<PlayerMatchStat> PlayerMatchStats => Set<PlayerMatchStat>();
    public DbSet<ShotEvent> Shots => Set<ShotEvent>();
    public DbSet<PassLink> PassLinks => Set<PassLink>();
    public DbSet<PlayerPosition> PlayerPositions => Set<PlayerPosition>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Column names come from the snake_case naming convention (see Program.cs);
        // table names are set here because they don't all match the class names.
        model.Entity<Competition>(e =>
        {
            e.ToTable("competitions");
            e.HasKey(c => new { c.CompetitionId, c.SeasonId });
        });

        model.Entity<Team>(e =>
        {
            e.ToTable("teams");
            e.HasKey(t => t.TeamId);
        });

        model.Entity<Player>(e =>
        {
            e.ToTable("players");
            e.HasKey(p => p.PlayerId);
        });

        model.Entity<Match>(e =>
        {
            e.ToTable("matches");
            e.HasKey(m => m.MatchId);
            e.HasOne(m => m.HomeTeam).WithMany().HasForeignKey(m => m.HomeTeamId);
            e.HasOne(m => m.AwayTeam).WithMany().HasForeignKey(m => m.AwayTeamId);
        });

        model.Entity<PlayerMatchStat>(e =>
        {
            e.ToTable("player_match_stats");
            e.HasKey(s => new { s.MatchId, s.PlayerId });
            e.HasOne(s => s.Match).WithMany().HasForeignKey(s => s.MatchId);
            e.HasOne(s => s.Player).WithMany().HasForeignKey(s => s.PlayerId);
        });

        model.Entity<ShotEvent>(e =>
        {
            e.ToTable("shots");
            e.HasKey(s => s.EventId);
            e.HasOne(s => s.Player).WithMany().HasForeignKey(s => s.PlayerId);
        });

        model.Entity<PassLink>(e =>
        {
            e.ToTable("pass_links");
            e.HasKey(l => new { l.MatchId, l.PasserId, l.RecipientId });
        });

        model.Entity<PlayerPosition>(e =>
        {
            e.ToTable("player_positions");
            e.HasKey(p => new { p.MatchId, p.PlayerId });
            e.HasOne(p => p.Player).WithMany().HasForeignKey(p => p.PlayerId);
        });
    }
}
