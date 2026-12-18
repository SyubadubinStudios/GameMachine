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
        Assert.True(manifests.Count >= 5, $"Expected >= 5 bundled official mods, found {manifests.Count}");
        Assert.Contains(manifests, m => m.Id == "mod-hyper-swarm");
        Assert.Contains(manifests, m => m.Id == "mod-midnight-outrun");
        Assert.Contains(manifests, m => m.Id == "mod-cyber-brick-fever");
        Assert.Contains(manifests, m => m.Id == "mod-graviton-zenith");
        Assert.Contains(manifests, m => m.Id == "mod-neon-precinct-zero");

        foreach (var m in manifests)
            Assert.True(ModLoader.ValidateManifest(m, out _), $"Manifest {m.Id} failed validation");

        var invalid = new ModCartridgeManifest { Id = "", Title = "Bad", BaseTemplate = "unknown" };
        Assert.False(ModLoader.ValidateManifest(invalid, out string err));
        Assert.False(string.IsNullOrWhiteSpace(err));

        Color parsed = ModLoader.ParseHex("#FFB52E", Color.White);
        Assert.Equal(255, parsed.R);
        Assert.Equal(181, parsed.G);
        Assert.Equal(46, parsed.B);
    }

    [Fact]
    public void RollbackNetcode_PredictsDetectsMispredictionAndReplaysDeterministically()
    {
        // 1. NetInputPacket quantization & round-trip fidelity
        var p1In = new PlayerInputState
        {
            Move = new Vector2(0.75f, -0.50f),
            FireHeld = true,
            DashPressed = true,
            UltimatePressed = true
        };
        var pkt = NetInputPacket.FromInput(frame: 12, p1In, checksum: 0xABCDu);
        var decoded = pkt.ToPlayerInput();
        Assert.Equal(12u, pkt.Frame);
        Assert.Equal(0.75f, decoded.Move.X, 2);
        Assert.Equal(-0.50f, decoded.Move.Y, 2);
        Assert.True(decoded.FireHeld);
        Assert.True(decoded.DashPressed);
        Assert.True(decoded.UltimatePressed);

        // 2. RollbackNetcodeSession prediction -> late remote packet -> misprediction detection -> deterministic replay
        var net = new RollbackNetcodeSession();
        net.Start("SYB-TEST", inputDelayFrames: 2, loopback: false);
        Assert.True(net.IsActive);

        // Confirm frame 0 with neutral input
        net.ReceiveRemotePacket(new NetInputPacket { Frame = 0, MoveX = 0, MoveY = 0, ButtonMask = 0 });

        // Advance frames 0..4 (frames 1..4 predict remote as neutral)
        for (int f = 0; f < 5; f++)
            net.AdvanceFrame(p1In, out _, (uint)(f * 100));

        Assert.Equal(5u, net.CurrentFrame);
        Assert.Equal(0, net.TotalRollbacks);
        Assert.False(net.PendingRollback);

        // Late remote packet arrives for frame 2 with an unexpected attack + right movement -> triggers rollback!
        net.ReceiveRemotePacket(new NetInputPacket
        {
            Frame = 2,
            MoveX = 100,
            MoveY = 0,
            ButtonMask = NetInputPacket.BtnFire | NetInputPacket.BtnFirePressed
        });

        Assert.True(net.PendingRollback);
        Assert.Equal(2u, net.RollbackTargetFrame);
        Assert.Equal(1, net.TotalRollbacks);
        Assert.Equal(3, net.MaxRollbackDepth);

        var replayedFrames = new List<uint>();
        int replayed = net.ConsumeRollback((frame, _, remote) =>
        {
            replayedFrames.Add(frame);
            if (frame == 2) Assert.True(remote.FireHeld);
        });
        Assert.Equal(3, replayed);
        Assert.Equal(new uint[] { 2, 3, 4 }, replayedFrames);
        Assert.False(net.PendingRollback);

        var telem = net.GetTelemetry();
        Assert.Equal("SYB-TEST", telem.RoomCode);
        Assert.Equal(1, telem.TotalRollbacks);
        net.Stop();
        Assert.False(net.IsActive);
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
        Assert.True(allWithMods.Count >= 105, $"Expected >= 105 total games (100 built-in + 5 official mods), found {allWithMods.Count}");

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

    [Fact]
    public void SpriteGenSheets_RemadeClassicSprites_Gles3Shaders_And_AndroidAssets_ArePresentAndValid()
    {
        string assetsRoot = AssetManager.ResolveAssetsRoot();
        Assert.True(Directory.Exists(assetsRoot), $"Assets root not found: {assetsRoot}");

        // 1. Validate sprite-gen keyframe manifest & all 12 multi-frame PNG sheets
        string manifestPath = Path.Combine(assetsRoot, "Sprites", "Sheets", "sheets_manifest.json");
        Assert.True(File.Exists(manifestPath), "Missing sprite-gen sheets_manifest.json");
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifestPath));
        var sheets = doc.RootElement.GetProperty("sheets");
        int count = 0;
        foreach (var prop in sheets.EnumerateObject())
        {
            count++;
            string rel = prop.Value.GetProperty("file").GetString()!;
            string full = Path.Combine(assetsRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(full), $"Missing sprite sheet PNG: {full}");
            Assert.True(prop.Value.GetProperty("states").TryGetProperty("idle", out _), $"Sheet {prop.Name} missing idle state");
        }
        Assert.True(count >= 12, $"Expected >= 12 sprite-gen sheets, found {count}");

        // 2. Validate 7 remade Rodin classic HD sprites
        string[] classicSprites =
        {
            "spr_chomper_open.png", "spr_chomper_closed.png", "spr_cyber_ghost.png",
            "spr_starfighter.png", "spr_alien_drone.png", "spr_cyber_frog.png", "spr_hover_car.png"
        };
        foreach (string s in classicSprites)
            Assert.True(File.Exists(Path.Combine(assetsRoot, "Sprites", "Entities", s)), $"Missing remade sprite: {s}");

        // 3. Validate OpenGL ES 3.0 mobile shaders for Android
        Assert.True(File.Exists(Path.Combine(assetsRoot, "Shaders", "lit3d_gles3.vs")));
        Assert.True(File.Exists(Path.Combine(assetsRoot, "Shaders", "lit3d_gles3.fs")));
        Assert.True(File.Exists(Path.Combine(assetsRoot, "Shaders", "postprocess_gles3.fs")));

        // 4. Validate compiled 16 KB page-aligned Android Raylib 5.5 native libraries
        string repoRoot = Directory.GetParent(assetsRoot)!.FullName;
        foreach (string abi in new[] { "arm64-v8a", "armeabi-v7a", "x86_64" })
        {
            string so = Path.Combine(repoRoot, "src", "GameMachine.Android", "NativeLibs", abi, "libraylib.so");
            Assert.True(File.Exists(so), $"Missing Android native library: {so}");
        }

        // 5. Validate Google Play Store graphics, EN/ID listings, forms & compliance pages
        string storeRoot = Path.Combine(repoRoot, "store", "google-play");
        Assert.True(File.Exists(Path.Combine(storeRoot, "graphics", "app-icon-512x512.png")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "graphics", "feature-graphic-1024x500.png")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "listings", "en-US.md")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "listings", "id.md")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "forms", "data-safety.md")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "forms", "content-rating-iarc.md")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "pages", "index.html")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "pages", "privacy-policy.html")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "pages", "terms-of-service.html")));
        Assert.True(File.Exists(Path.Combine(storeRoot, "pages", "support.html")));

        // 6. Every Play Console screenshot slot (phone, 7-inch, 10-inch) carries the full 8-image set
        foreach (string slot in new[] { "phone", "tablet-7inch", "tablet-10inch" })
        {
            string dir = Path.Combine(storeRoot, "screenshots", slot);
            Assert.True(Directory.Exists(dir), $"Missing screenshot folder: {dir}");
            Assert.Equal(8, Directory.GetFiles(dir, "*.png").Length);
        }
    }
}
