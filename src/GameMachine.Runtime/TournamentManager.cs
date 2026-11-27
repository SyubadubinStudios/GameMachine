using GameMachine.Engine;

namespace GameMachine.Runtime;

public sealed record TournamentBracketEntry(string PlayerName, string Region, int Score);

public sealed class TournamentDefinition
{
    public string Id { get; init; } = string.Empty;
    public string TitleEn { get; init; } = string.Empty;
    public string TitleId { get; init; } = string.Empty;
    public string CadenceEn { get; init; } = string.Empty;
    public string CadenceId { get; init; } = string.Empty;
    public string FeaturedGameId { get; init; } = string.Empty;
    public int TargetScore { get; init; }
    public int PrizeTokens { get; init; }
    public string SeasonTag { get; init; } = "S01";
    public List<TournamentBracketEntry> Standings { get; init; } = new();
}

/// <summary>
/// Manages Weekly Tournaments, Monthly Championships, Community Marathons, and Seasonal Events.
/// </summary>
public sealed class TournamentManager
{
    private readonly List<TournamentDefinition> _events = new();
    public IReadOnlyList<TournamentDefinition> Events => _events;

    public TournamentManager()
    {
        _events.AddRange(new[]
        {
            new TournamentDefinition
            {
                Id = "weekly-velocity",
                TitleEn = "Neon Velocity Weekly Cup",
                TitleId = "Piala Mingguan Neon Velocity",
                CadenceEn = "WEEKLY CUP · ACTIVE",
                CadenceId = "PIALA MINGGUAN · AKTIF",
                FeaturedGameId = "sunset-horizon-3d",
                TargetScore = 6000,
                PrizeTokens = 2500,
                Standings = new()
                {
                    new("ARIANA", "ID", 11900),
                    new("SYUBADUBIN", "ID", 10450),
                    new("TAKUMI_86", "JP", 9600),
                    new("NOVA_77", "US", 8200)
                }
            },
            new TournamentDefinition
            {
                Id = "monthly-iron-ring",
                TitleEn = "Syubadubin Grand 3D Championship",
                TitleId = "Kejuaraan Akbar 3D Syubadubin",
                CadenceEn = "MONTHLY CHAMPIONSHIP",
                CadenceId = "KEJUARAAN BULANAN",
                FeaturedGameId = "poly-fighters-3d",
                TargetScore = 5000,
                PrizeTokens = 5000,
                Standings = new()
                {
                    new("MISCHA", "ID", 10800),
                    new("KAZUYA", "JP", 9900),
                    new("FADHILA", "ID", 9250),
                    new("VIPER_SG", "SG", 7800)
                }
            },
            new TournamentDefinition
            {
                Id = "seasonal-rally",
                TitleEn = "Season 01: Canyon Rally Invitational",
                TitleId = "Musim 01: Undangan Reli Ngarai 3D",
                CadenceEn = "SEASONAL EVENT · S01",
                CadenceId = "ACARA MUSIMAN · S01",
                FeaturedGameId = "canyon-rally-3d",
                TargetScore = 5500,
                PrizeTokens = 3500,
                Standings = new()
                {
                    new("ARIANA", "ID", 12400),
                    new("DRIFT_KING", "JP", 11100),
                    new("BIMA_RALLY", "ID", 9750),
                    new("REX_99", "AU", 8400)
                }
            },
            new TournamentDefinition
            {
                Id = "community-sky-ace",
                TitleEn = "Community Starfighter Ace Marathon",
                TitleId = "Maraton Komunitas Pilot Antariksa",
                CadenceEn = "COMMUNITY EVENT",
                CadenceId = "ACARA KOMUNITAS",
                FeaturedGameId = "afterburn-strike-3d",
                TargetScore = 4500,
                PrizeTokens = 2000,
                Standings = new()
                {
                    new("SYUBADUBIN", "ID", 13100),
                    new("STAR_ACE", "US", 10900),
                    new("SORA_JP", "JP", 9400),
                    new("KAI_ID", "ID", 8150)
                }
            }
        });
    }

    public int RecordTournamentScore(string gameId, string playerName, int score, ProfileStore profile)
    {
        int rewarded = 0;
        foreach (var ev in _events)
        {
            if (!ev.FeaturedGameId.Equals(gameId, StringComparison.OrdinalIgnoreCase)) continue;
            if (score <= 0) continue;

            ev.Standings.Add(new TournamentBracketEntry(playerName.ToUpperInvariant(), "ID", score));
            var sorted = ev.Standings.OrderByDescending(s => s.Score).Take(6).ToList();
            ev.Standings.Clear();
            ev.Standings.AddRange(sorted);

            if (score >= ev.TargetScore)
            {
                int bonus = ev.PrizeTokens / 10;
                profile.Data.Tokens += bonus;
                rewarded += bonus;
            }
        }
        if (rewarded > 0) profile.Save();
        return rewarded;
    }
}
