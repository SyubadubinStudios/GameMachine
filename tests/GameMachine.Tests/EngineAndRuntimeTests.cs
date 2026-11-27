using System.Numerics;
using GameMachine.Engine;
using GameMachine.Games;
using GameMachine.Runtime;
using Raylib_cs;
using Xunit;

namespace GameMachine.Tests;

public sealed class EngineAndRuntimeTests
{
    [Fact]
    public void ParticleSystem_FixedPool_NeverExceedsCapacityAndUpdatesCleanly()
    {
        var ps = new ParticleSystem(capacity: 128);
        for (int i = 0; i < 300; i++)
            ps.SpawnExplosion(new Vector2(100, 100), Palette.MarqueeAmber, Palette.CandyRed, 10);

        ps.Update(0.016f);
        Assert.InRange(ps.ActiveParticleCount, 1, ps.Capacity);

        for (int f = 0; f < 180; f++) ps.Update(0.016f);
        Assert.Equal(0, ps.ActiveParticleCount);
    }

    [Fact]
    public void Physics2D_CollisionsAndWrapping_AreAccurate()
    {
        Assert.True(Physics2D.CircleCircle(new Vector2(0, 0), 10, new Vector2(15, 0), 6));
        Assert.False(Physics2D.CircleCircle(new Vector2(0, 0), 5, new Vector2(20, 0), 5));
        Assert.True(Physics2D.CircleRect(new Vector2(5, 5), 4, new Rectangle(0, 0, 10, 10)));

        var wrapped = Physics2D.WrapPosition(new Vector2(-5, 750), 0, 1280, 56, 700);
        Assert.Equal(1280f, wrapped.X);
        Assert.Equal(56f, wrapped.Y);
    }

    private enum TestState { Idle, Chase, Attack }

    [Fact]
    public void AiStateMachine_TracksTransitionsAndElapsedTime()
    {
        var fsm = new AiStateMachine<TestState>(TestState.Idle);
        fsm.Tick(0.5f);
        Assert.Equal(0.5f, fsm.StateTimer, 3);

        fsm.Transition(TestState.Chase);
        Assert.Equal(TestState.Chase, fsm.Current);
        Assert.Equal(TestState.Idle, fsm.Previous);
        Assert.Equal(0f, fsm.StateTimer, 3);
    }

    [Fact]
    public void GameSettings_DefaultsToKeyboardAndMouse_AndSupportsShaderPacksAndHandheldProfile()
    {
        var settings = new GameSettings();
        Assert.Equal(InputDevicePreference.KeyboardMouse, settings.InputDevice);
        Assert.Equal(120, settings.TargetFps);
        Assert.Equal(ShaderPackId.CandyHdr, settings.ShaderPack);
        Assert.Equal(PlatformUiProfile.Desktop, settings.UiProfile);

        Localization.Current = AppLanguage.English;
        Assert.Contains("Ariana Mischa Fadhila", Localization.T("app.credit.full"));
        Localization.Current = AppLanguage.Indonesian;
        Assert.Contains("Syubadubin Studios", Localization.T("app.credit.full"));
        Localization.Current = AppLanguage.English;
    }

    [Fact]
    public void ProfileStore_And_TournamentManager_RecordScoresAndAwardTokens()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"gm_test_{Guid.NewGuid():N}.json");
        try
        {
            var store = new ProfileStore(tempFile);
            int tokensBefore = store.Data.Tokens;
            store.RecordSessionResult("neon-muncher", "ARIANA", 16000, 15, 2, 45f, victory: true, perfectRun: true, twoPlayer: true);

            Assert.Equal(16000, store.GetBestScore("neon-muncher"));
            Assert.Contains("arcade_legend", store.Data.UnlockedAchievements);
            Assert.Contains("combo_architect", store.Data.UnlockedAchievements);
            Assert.Contains("perfect_run", store.Data.UnlockedAchievements);
            Assert.Contains("speed_runner", store.Data.UnlockedAchievements);
            Assert.Contains("couch_champion", store.Data.UnlockedAchievements);
            Assert.Equal("ARIANA", store.Data.Leaderboards[0].PlayerName);

            var tm = new TournamentManager();
            int prize = tm.RecordTournamentScore("sunset-horizon-3d", "ARIANA", 14500, store);
            Assert.True(prize > 0);
            Assert.True(store.Data.Tokens > tokensBefore);
            Assert.Equal(14500, tm.Events[0].Standings[0].Score);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void ModLoader_DiscoversAndParsesCommunityModCartridges()
    {
        var manifests = ModLoader.DiscoverManifests();
        Assert.True(manifests.Count >= 2, $"Expected >= 2 bundled example mods, found {manifests.Count}");
        Assert.Contains(manifests, m => m.Id == "mod-hyper-swarm");
        Assert.Contains(manifests, m => m.Id == "mod-midnight-outrun");

        Color parsed = ModLoader.ParseHex("#FFB52E", Color.White);
        Assert.Equal(255, parsed.R);
        Assert.Equal(181, parsed.G);
        Assert.Equal(46, parsed.B);
    }

    [Fact]
    public void CabinetSkins_PartyMode_And_PlatformSdkBridge_WorkCleanly()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"gm_party_{Guid.NewGuid():N}.json");
        try
        {
            var store = new ProfileStore(tempFile);
            store.Data.Tokens = 500;
            var settings = new GameSettings();

            var emerald = CabinetSkins.GetById("cyber-emerald");
            Assert.True(store.TryUnlockOrEquipSkin(emerald, settings));
            Assert.Equal("cyber-emerald", settings.ActiveSkinId);
            Assert.Equal(350, store.Data.Tokens);

            Assert.True(store.ToggleFavorite("sunset-horizon-3d"));
            Assert.Contains("sunset-horizon-3d", store.Data.FavoriteGames);

            var party = new PartyModeManager();
            string g1 = party.StartParty(twoPlayer: true);
            Assert.True(party.IsActive);
            Assert.False(string.IsNullOrEmpty(g1));

            string? g2 = party.CompleteRoundAndAdvance(2500, store, out _);
            string? g3 = party.CompleteRoundAndAdvance(3200, store, out _);
            string? end = party.CompleteRoundAndAdvance(4100, store, out int bonus);
            Assert.NotNull(g2);
            Assert.NotNull(g3);
            Assert.Null(end);
            Assert.False(party.IsActive);
            Assert.Equal(9800, party.CumulativePartyScore);
            Assert.True(bonus >= 150);

            var platform = new PlatformSdkBridge();
            Assert.False(string.IsNullOrWhiteSpace(platform.PlatformLabel));
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void GameCatalog_ContainsAll100UniqueBuiltInGamesPlusMods_AndAllSimulateDeterministically()
    {
        var builtIn = GameCatalog.CreateAll(includeMods: false);
        Assert.Equal(100, builtIn.Count);
        Assert.Equal(100, builtIn.Select(g => g.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        Assert.Equal(30, builtIn.Count(g => g.Category == GameCategory.Classic));
        Assert.Equal(15, builtIn.Count(g => g.Category == GameCategory.BeatEmUp));
        Assert.Equal(15, builtIn.Count(g => g.Category == GameCategory.Fighting));
        Assert.Equal(15, builtIn.Count(g => g.Category == GameCategory.RunAndGun));
        Assert.Equal(13, builtIn.Count(g => g.Category == GameCategory.Racing));
        Assert.Equal(12, builtIn.Count(g => g.Category == GameCategory.LightGun));
        Assert.Equal(30, builtIn.Count(g => g.Is3D));

        var allWithMods = GameCatalog.CreateAll(includeMods: true);
        Assert.True(allWithMods.Count >= 102);

        // Instantiate and run deterministic Start + Update steps across EVERY SINGLE ONE of the 102+ games!
        string tempProfile = Path.Combine(Path.GetTempPath(), $"gm_sim100_{Guid.NewGuid():N}.json");
        try
        {
            var ctx = new GameContext(
                new AssetManager(),
                new InputManager(),
                new AudioSynthEngine(),
                new ParticleSystem(256),
                new CameraFx(),
                new GameSettings(),
                new ProfileStore(tempProfile));

            foreach (var desc in allWithMods)
            {
                var game = desc.Factory();
                game.Start(ctx);
                for (int step = 0; step < 5; step++)
                {
                    ctx.TickSession(1f / 120f);
                    game.Update(ctx, 1f / 120f);
                }
                Assert.False(string.IsNullOrWhiteSpace(game.GetObjectiveText(ctx)));
            }
        }
        finally
        {
            if (File.Exists(tempProfile)) File.Delete(tempProfile);
        }
    }
}
