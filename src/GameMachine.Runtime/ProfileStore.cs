using System.Text.Json;
using GameMachine.Engine;

namespace GameMachine.Runtime;

public sealed class LeaderboardEntry
{
    public string GameId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Grade { get; set; } = "B";
    public string Region { get; set; } = "ID";
    public DateTime RecordedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AchievementRecord
{
    public string Id { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleId { get; set; } = string.Empty;
    public string DescEn { get; set; } = string.Empty;
    public string DescId { get; set; } = string.Empty;
    public int RewardTokens { get; set; }
    public bool Unlocked { get; set; }
}

public sealed class DailyMissionRecord
{
    public string Id { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleId { get; set; } = string.Empty;
    public int Progress { get; set; }
    public int Target { get; set; }
    public int RewardTokens { get; set; }
    public bool Completed => Progress >= Target;
}

public sealed class ProfileData
{
    public int Tokens { get; set; } = 120;
    public int TotalPlays { get; set; }
    public long CumulativeScore { get; set; }
    public HashSet<string> PlayedGames { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> BestScores { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<LeaderboardEntry> Leaderboards { get; set; } = new();
    public HashSet<string> UnlockedAchievements { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> UnlockedSkins { get; set; } = new(StringComparer.OrdinalIgnoreCase) { "midnight-candy" };
    public HashSet<string> FavoriteGames { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int MissionPlaysToday { get; set; }
    public int MissionScoreToday { get; set; }
    public int MissionUltimatesToday { get; set; }
}

/// <summary>
/// Manages local + online-sync-ready Player Profile, Achievements, Daily Missions,
/// Arcade Tokens, and Global/Seasonal Leaderboards.
/// </summary>
public sealed class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly string _path;
    public ProfileData Data { get; private set; } = new();

    public IReadOnlyList<AchievementRecord> Achievements => _achievements;
    private readonly List<AchievementRecord> _achievements = new();

    public ProfileStore(string? customPath = null)
    {
        _path = customPath ?? Path.Combine(GameSettings.GetConfigDirectory(), "profile.json");
        BuildAchievementDefinitions();
        Load();
    }

    private void BuildAchievementDefinitions()
    {
        _achievements.Clear();
        _achievements.AddRange(new[]
        {
            new AchievementRecord { Id = "arcade_legend", TitleEn = "Arcade Legend", TitleId = "Legenda Arcade", DescEn = "Reach 10,000 points in any game", DescId = "Capai 10.000 poin di game mana pun", RewardTokens = 100 },
            new AchievementRecord { Id = "coin_master", TitleEn = "Coin Master", TitleId = "Penguasa Koin", DescEn = "Accumulate 250 Arcade Tokens", DescId = "Kumpulkan 250 Koin Arcade", RewardTokens = 75 },
            new AchievementRecord { Id = "retro_god", TitleEn = "Retro God", TitleId = "Dewa Retro", DescEn = "Play 5 different arcade cabinets", DescId = "Mainkan 5 mesin arcade berbeda", RewardTokens = 120 },
            new AchievementRecord { Id = "perfect_run", TitleEn = "Perfect Run", TitleId = "Laju Sempurna", DescEn = "Clear a game without taking damage", DescId = "Selesaikan game tanpa terkena serangan", RewardTokens = 150 },
            new AchievementRecord { Id = "speed_runner", TitleEn = "Speed Runner", TitleId = "Pelari Cepat", DescEn = "Win a stage in under 75 seconds", DescId = "Menangkan stage di bawah 75 detik", RewardTokens = 100 },
            new AchievementRecord { Id = "combo_architect", TitleEn = "Combo Architect", TitleId = "Arsitek Kombo", DescEn = "Achieve a 12x combo streak", DescId = "Capai rangkaian kombo 12x", RewardTokens = 80 },
            new AchievementRecord { Id = "ultimate_unleashed", TitleEn = "Ultimate Unleashed", TitleId = "Kekuatan Ultimate", DescEn = "Activate an Ultimate Skill in battle", DescId = "Aktifkan Jurus Ultimate saat bertarung", RewardTokens = 50 },
            new AchievementRecord { Id = "pioneer_3d", TitleEn = "3D Reborn Pioneer", TitleId = "Pelopor 3D Reborn", DescEn = "Play any 3D Racing, Fighting, or Light Gun game", DescId = "Mainkan game 3D Balapan, Fighting, atau Tembak", RewardTokens = 60 },
            new AchievementRecord { Id = "couch_champion", TitleEn = "Couch Co-op Champion", TitleId = "Juara Ko-op Lokal", DescEn = "Complete a 2-Player Local session", DescId = "Selesaikan sesi 2 Pemain Lokal", RewardTokens = 90 },
            new AchievementRecord { Id = "first_insert", TitleEn = "Insert Coin", TitleId = "Masukkan Koin", DescEn = "Launch your first Game Machine cabinet", DescId = "Jalankan kabinet Game Machine pertamamu", RewardTokens = 40 }
        });
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var loaded = JsonSerializer.Deserialize<ProfileData>(File.ReadAllText(_path), JsonOpts);
                if (loaded is not null) Data = loaded;
            }
        }
        catch
        {
            Data = new ProfileData();
        }

        if (Data.Leaderboards.Count == 0)
            SeedHallOfFame();

        SyncAchievementFlags();
    }

    public void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_path, JsonSerializer.Serialize(Data, JsonOpts));
        }
        catch
        {
            // Ignore write errors in sandboxed folders
        }
    }

    public int GetBestScore(string gameId) => Data.BestScores.TryGetValue(gameId, out int s) ? s : 0;

    public bool ToggleFavorite(string gameId)
    {
        bool added = Data.FavoriteGames.Add(gameId);
        if (!added) Data.FavoriteGames.Remove(gameId);
        Save();
        return added;
    }

    public bool TryUnlockOrEquipSkin(CabinetSkin skin, GameSettings settings)
    {
        if (Data.UnlockedSkins.Contains(skin.Id))
        {
            settings.ActiveSkinId = skin.Id;
            settings.Save();
            return true;
        }
        if (Data.Tokens < skin.CostTokens) return false;
        Data.Tokens -= skin.CostTokens;
        Data.UnlockedSkins.Add(skin.Id);
        settings.ActiveSkinId = skin.Id;
        settings.Save();
        Save();
        return true;
    }

    public List<DailyMissionRecord> GetDailyMissions() => new()
    {
        new DailyMissionRecord
        {
            Id = "daily_plays",
            TitleEn = "Launch 3 Arcade Cabinets",
            TitleId = "Mainkan 3 Kabinet Arcade",
            Progress = Math.Min(3, Data.MissionPlaysToday),
            Target = 3,
            RewardTokens = 50
        },
        new DailyMissionRecord
        {
            Id = "daily_score",
            TitleEn = "Score 5,000 Total Points",
            TitleId = "Kumpulkan 5.000 Total Poin",
            Progress = Math.Min(5000, Data.MissionScoreToday),
            Target = 5000,
            RewardTokens = 75
        },
        new DailyMissionRecord
        {
            Id = "daily_ult",
            TitleEn = "Unleash 2 Ultimate Skills",
            TitleId = "Gunakan 2 Jurus Ultimate",
            Progress = Math.Min(2, Data.MissionUltimatesToday),
            Target = 2,
            RewardTokens = 60
        }
    };

    public void RecordGameLaunch(GameDescriptor desc)
    {
        Data.TotalPlays++;
        Data.MissionPlaysToday++;
        Data.PlayedGames.Add(desc.Id);
        Unlock("first_insert");
        if (desc.Is3D) Unlock("pioneer_3d");
        if (Data.PlayedGames.Count >= 5) Unlock("retro_god");
        Save();
    }

    public void RecordSessionResult(
        string gameId,
        string playerName,
        int score,
        int maxCombo,
        int ultimatesUsed,
        float elapsedSeconds,
        bool victory,
        bool perfectRun,
        bool twoPlayer)
    {
        Data.CumulativeScore += score;
        Data.MissionScoreToday += score;
        Data.MissionUltimatesToday += ultimatesUsed;
        Data.Tokens += Math.Max(5, score / 450);

        if (!Data.BestScores.TryGetValue(gameId, out int prev) || score > prev)
            Data.BestScores[gameId] = score;

        if (score > 0)
        {
            string grade = score >= 12000 ? "S" : (score >= 6500 || victory ? "A" : (score >= 2800 ? "B" : "C"));
            Data.Leaderboards.Add(new LeaderboardEntry
            {
                GameId = gameId,
                PlayerName = string.IsNullOrWhiteSpace(playerName) ? "PLAYER" : playerName.ToUpperInvariant(),
                Score = score,
                Grade = grade,
                Region = "ID",
                RecordedUtc = DateTime.UtcNow
            });
            Data.Leaderboards = Data.Leaderboards
                .OrderByDescending(e => e.Score)
                .Take(60)
                .ToList();
        }

        if (score >= 10000) Unlock("arcade_legend");
        if (maxCombo >= 12) Unlock("combo_architect");
        if (ultimatesUsed > 0) Unlock("ultimate_unleashed");
        if (perfectRun) Unlock("perfect_run");
        if (victory && elapsedSeconds <= 75f) Unlock("speed_runner");
        if (twoPlayer) Unlock("couch_champion");
        if (Data.Tokens >= 250) Unlock("coin_master");

        Save();
    }

    private void Unlock(string achievementId)
    {
        if (Data.UnlockedAchievements.Add(achievementId))
        {
            var def = _achievements.FirstOrDefault(a => a.Id == achievementId);
            if (def is not null)
            {
                def.Unlocked = true;
                Data.Tokens += def.RewardTokens;
            }
        }
    }

    private void SyncAchievementFlags()
    {
        foreach (var a in _achievements)
            a.Unlocked = Data.UnlockedAchievements.Contains(a.Id);
    }

    private void SeedHallOfFame()
    {
        Data.Leaderboards = new List<LeaderboardEntry>
        {
            new() { GameId = "neon-muncher",      PlayerName = "ARIANA",    Score = 14800, Grade = "S", Region = "ID" },
            new() { GameId = "star-vanguard",     PlayerName = "SYUBADUBIN",Score = 13250, Grade = "S", Region = "ID" },
            new() { GameId = "sunset-horizon-3d", PlayerName = "MISCHA",    Score = 11900, Grade = "A", Region = "ID" },
            new() { GameId = "metro-brawlers",    PlayerName = "KAZUYA",    Score = 10400, Grade = "A", Region = "JP" },
            new() { GameId = "poly-fighters-3d",  PlayerName = "FADHILA",   Score = 9850,  Grade = "A", Region = "ID" },
            new() { GameId = "chrome-commando",   PlayerName = "NOVA_77",   Score = 9200,  Grade = "A", Region = "US" },
            new() { GameId = "crisis-protocol-3d",PlayerName = "VIPER",     Score = 8750,  Grade = "A", Region = "SG" },
            new() { GameId = "apex-velocity-3d",  PlayerName = "DRIFTER",   Score = 8100,  Grade = "B", Region = "JP" }
        };
    }
}
