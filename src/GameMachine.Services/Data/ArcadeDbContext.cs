using Microsoft.EntityFrameworkCore;

namespace GameMachine.Services.Data;

public sealed class LeaderboardEntity
{
    public int Id { get; set; }
    public string GameId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Region { get; set; } = "ID";
    public string Season { get; set; } = "S01";
    public DateTime RecordedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ArcadeDbContext : DbContext
{
    public ArcadeDbContext(DbContextOptions<ArcadeDbContext> options) : base(options) { }
    public DbSet<LeaderboardEntity> Leaderboards => Set<LeaderboardEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LeaderboardEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.GameId, x.Score });
            e.HasIndex(x => x.Region);
            e.Property(x => x.GameId).HasMaxLength(64).IsRequired();
            e.Property(x => x.PlayerName).HasMaxLength(32).IsRequired();
            e.Property(x => x.Region).HasMaxLength(8).IsRequired();
            e.Property(x => x.Season).HasMaxLength(16).IsRequired();
        });
    }

    public static void EnsureSeeded(ArcadeDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Leaderboards.Any()) return;

        db.Leaderboards.AddRange(
            new LeaderboardEntity { GameId = "neon-muncher", PlayerName = "ARIANA", Score = 14800, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "star-vanguard", PlayerName = "SYUBADUBIN", Score = 13250, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "sunset-horizon-3d", PlayerName = "MISCHA", Score = 11900, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "poly-fighters-3d", PlayerName = "FADHILA", Score = 9850, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "canyon-rally-3d", PlayerName = "ARIANA", Score = 12400, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "afterburn-strike-3d", PlayerName = "SYUBADUBIN", Score = 13100, Region = "ID", Season = "S01" },
            new LeaderboardEntity { GameId = "metro-brawlers", PlayerName = "KAZUYA", Score = 10400, Region = "JP", Season = "S01" },
            new LeaderboardEntity { GameId = "chrome-commando", PlayerName = "NOVA_77", Score = 9200, Region = "US", Season = "S01" }
        );
        db.SaveChanges();
    }
}
