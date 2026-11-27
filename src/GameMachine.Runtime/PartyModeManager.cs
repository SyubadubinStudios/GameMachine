namespace GameMachine.Runtime;

/// <summary>
/// Local Couch Party Gauntlet Mode ("Party Mode" from solution-design.md).
/// Runs a curated 3-game arcade marathon (Classic -> Action/3D -> Finale) for 1P or 2P Local Co-op/Vs
/// and crowns the Party Champion with bonus Arcade Tokens!
/// </summary>
public sealed class PartyModeManager
{
    private static readonly string[][] Playlists =
    {
        new[] { "neon-muncher", "sunset-horizon-3d", "poly-fighters-3d" },
        new[] { "prism-pyramid", "metro-brawlers", "canyon-rally-3d" },
        new[] { "photon-breaker", "chrome-commando", "afterburn-strike-3d" },
        new[] { "hyper-disc", "crisis-protocol-3d", "star-vanguard" }
    };

    public bool IsActive { get; private set; }
    public int RoundIndex { get; private set; }
    public int TotalRounds => _playlist.Length;
    public int CumulativePartyScore { get; private set; }
    public bool TwoPlayerParty { get; private set; }
    public string PlaylistTitle { get; private set; } = string.Empty;

    private string[] _playlist = Playlists[0];
    private int _playlistIdx;

    public string StartParty(bool twoPlayer)
    {
        _playlist = Playlists[_playlistIdx % Playlists.Length];
        _playlistIdx++;
        PlaylistTitle = $"PARTY GAUNTLET #{_playlistIdx}";
        TwoPlayerParty = twoPlayer;
        RoundIndex = 0;
        CumulativePartyScore = 0;
        IsActive = true;
        return _playlist[0];
    }

    public string? CompleteRoundAndAdvance(int roundScore, ProfileStore profile, out int bonusTokens)
    {
        bonusTokens = 0;
        if (!IsActive) return null;

        CumulativePartyScore += roundScore;
        RoundIndex++;
        if (RoundIndex >= _playlist.Length)
        {
            IsActive = false;
            bonusTokens = Math.Max(150, CumulativePartyScore / 50);
            profile.Data.Tokens += bonusTokens;
            profile.Save();
            return null;
        }
        return _playlist[RoundIndex];
    }

    public void Cancel() => IsActive = false;
}
