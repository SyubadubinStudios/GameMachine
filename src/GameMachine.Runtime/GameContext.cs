using System.Numerics;
using GameMachine.Engine;
using Raylib_cs;

namespace GameMachine.Runtime;

public interface IArcadeGame
{
    GameDescriptor Descriptor { get; }
    void Start(GameContext ctx);
    void Update(GameContext ctx, float dt);
    void Render(GameContext ctx);
    string GetObjectiveText(GameContext ctx);
}

/// <summary>
/// Shared session runtime context injected into every arcade game, providing unified access to
/// engine services, modern Combo/Dash/Ultimate mechanics, score tracking, and achievement hooks.
/// </summary>
public sealed class GameContext
{
    public const int Width = InputManager.VirtualWidth;
    public const int Height = InputManager.VirtualHeight;

    public AssetManager Assets { get; }
    public InputManager Input { get; }
    public AudioSynthEngine Audio { get; }
    public ParticleSystem Particles { get; }
    public CameraFx CameraFx { get; }
    public GameSettings Settings { get; }
    public ProfileStore Profile { get; }
    public LiveServiceClient? LiveService { get; set; }
    public TournamentManager? Tournaments { get; set; }

    public bool TwoPlayerMode { get; set; }
    public int Score { get; set; }
    public int HighScore { get; set; }
    public int Combo { get; private set; }
    public int MaxCombo { get; private set; }
    public float ComboTimer { get; private set; }
    public float UltimateCharge { get; set; } // 0..100
    public float DashTimer { get; set; }      // >0 while dashing
    public float DashCooldown { get; set; }   // 0 when ready
    public int Lives { get; set; } = 3;
    public int Wave { get; set; } = 1;
    public bool IsBossActive { get; set; }
    public bool IsGameOver { get; private set; }
    public bool IsVictory { get; private set; }
    public float ElapsedSeconds { get; set; }
    public int UltimatesUsed { get; private set; }
    public bool TookDamageThisRun { get; private set; }
    public string ActiveGameId { get; private set; } = string.Empty;

    public bool IsUltimateReady => UltimateCharge >= 100f;
    public bool IsDashReady => DashCooldown <= 0f;
    public float ComboMultiplier => 1f + MathF.Min(4.0f, Combo * 0.15f);

    public GameContext(
        AssetManager assets,
        InputManager input,
        AudioSynthEngine audio,
        ParticleSystem particles,
        CameraFx cameraFx,
        GameSettings settings,
        ProfileStore profile)
    {
        Assets = assets;
        Input = input;
        Audio = audio;
        Particles = particles;
        CameraFx = cameraFx;
        Settings = settings;
        Profile = profile;
    }

    public void ResetSession(string gameId, int lives = 3, bool twoPlayer = false)
    {
        ActiveGameId = gameId;
        TwoPlayerMode = twoPlayer;
        Score = 0;
        HighScore = Profile.GetBestScore(gameId);
        Combo = 0;
        MaxCombo = 0;
        ComboTimer = 0f;
        UltimateCharge = 35f; // Start with generous partial bar for instant-play fun
        DashTimer = 0f;
        DashCooldown = 0f;
        Lives = lives;
        Wave = 1;
        IsBossActive = false;
        IsGameOver = false;
        IsVictory = false;
        ElapsedSeconds = 0f;
        UltimatesUsed = 0;
        TookDamageThisRun = false;

        Particles.Clear();
        CameraFx.Reset();
        Audio.SetMood(MusicMood.ActionSynth, 0.25f);
    }

    public void TickSession(float dt)
    {
        if (IsGameOver || IsVictory) return;
        ElapsedSeconds += dt;

        if (ComboTimer > 0f)
        {
            ComboTimer -= dt;
            if (ComboTimer <= 0f)
            {
                Combo = 0;
                ComboTimer = 0f;
            }
        }

        if (DashTimer > 0f) DashTimer = MathF.Max(0f, DashTimer - dt);
        if (DashCooldown > 0f) DashCooldown = MathF.Max(0f, DashCooldown - dt);

        UltimateCharge = MathF.Min(100f, UltimateCharge + dt * 2.2f);
        Audio.SetMood(IsBossActive ? MusicMood.BossBattle : MusicMood.ActionSynth,
                      Math.Clamp(Combo / 16f, 0.15f, 1.0f));
    }

    public int AddScore(int basePoints, Vector2? popupPos = null, bool incrementCombo = true)
    {
        if (incrementCombo)
        {
            Combo++;
            ComboTimer = 3.2f;
            if (Combo > MaxCombo) MaxCombo = Combo;
        }

        int gained = (int)MathF.Round(basePoints * ComboMultiplier);
        Score += gained;
        if (Score > HighScore) HighScore = Score;
        UltimateCharge = MathF.Min(100f, UltimateCharge + MathF.Min(16f, basePoints * 0.045f));

        if (popupPos.HasValue && gained > 0)
        {
            string label = Combo >= 3 ? $"+{gained} x{Combo}" : $"+{gained}";
            Color c = Combo >= 8 ? Palette.MarqueeAmber : (Combo >= 3 ? Palette.PhosphorMint : Palette.WarmIvory);
            Particles.SpawnPopup(popupPos.Value, label, c, Combo >= 8 ? 1.15f : 0.95f);
        }
        return gained;
    }

    public bool TryTriggerDash(float duration = 0.20f, float cooldown = 0.95f)
    {
        if (!IsDashReady) return false;
        DashTimer = duration;
        DashCooldown = cooldown;
        Audio.PlaySfx(SfxId.Dash);
        return true;
    }

    public bool TryConsumeUltimate()
    {
        if (!IsUltimateReady) return false;
        UltimateCharge = 0f;
        UltimatesUsed++;
        Audio.PlaySfx(SfxId.Ultimate);
        CameraFx.SlowMotion(0.35f, 0.35f);
        CameraFx.Flash(Palette.MarqueeAmber, 0.45f);
        CameraFx.AddTrauma(0.65f);
        return true;
    }

    public void RegisterPlayerDamage(Vector2 pos)
    {
        TookDamageThisRun = true;
        Combo = 0;
        ComboTimer = 0f;
        Lives = Math.Max(0, Lives - 1);
        Audio.PlaySfx(SfxId.HitHeavy);
        CameraFx.AddTrauma(0.70f);
        CameraFx.Flash(Palette.CandyRed, 0.42f);
        Particles.SpawnExplosion(pos, Palette.CandyRed, Palette.MarqueeAmber, 22, 230f, 65f);
        if (Lives <= 0)
            TriggerGameOver();
    }

    public void TriggerGameOver()
    {
        if (IsGameOver || IsVictory) return;
        IsGameOver = true;
        Audio.PlaySfx(SfxId.GameOver);
        Audio.SetMood(MusicMood.HubLounge, 0.1f);
        CommitResult(victory: false);
    }

    public void TriggerVictory()
    {
        if (IsGameOver || IsVictory) return;
        IsVictory = true;
        Score += 1500 + Lives * 350;
        if (Score > HighScore) HighScore = Score;
        Audio.PlaySfx(SfxId.Victory);
        Audio.SetMood(MusicMood.VictoryFanfare, 0.6f);
        CommitResult(victory: true);
    }

    private void CommitResult(bool victory)
    {
        Profile.RecordSessionResult(
            ActiveGameId,
            Settings.PlayerName,
            Score,
            MaxCombo,
            UltimatesUsed,
            ElapsedSeconds,
            victory,
            !TookDamageThisRun && victory,
            TwoPlayerMode);

        Tournaments?.RecordTournamentScore(ActiveGameId, Settings.PlayerName, Score, Profile);
        LiveService?.SubmitScoreFireAndForget(ActiveGameId, Settings.PlayerName, Score);
    }

    public string ComputeGrade()
    {
        if (Score >= 12000 || (IsVictory && !TookDamageThisRun)) return "S";
        if (Score >= 6500 || IsVictory) return "A";
        if (Score >= 2800) return "B";
        return "C";
    }
}
