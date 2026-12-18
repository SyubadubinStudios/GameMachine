using System.Numerics;
using GameMachine.Engine;
using GameMachine.Games;
using GameMachine.Launcher.Screens;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Launcher;

public enum AppScreen
{
    Hub,
    Playing,
    Netplay,
    Options,
    Skins,
    Leaderboards,
    Tournaments,
    Achievements,
    Credits
}

/// <summary>
/// Main cross-platform Raylib-cs Desktop &amp; Handheld Launcher + Arcade Runtime Host.
/// Drives 100 playable games + community Mods, 120 FPS fixed-timestep simulation,
/// 5 Community Shader Packs, Blender 3D Live Cabinet &amp; Trophy Bays, Online Live Sync, and Live Screenshot capture.
/// </summary>
public sealed class LauncherApp : IDisposable
{
    private readonly bool _autoCaptureMode;
    private readonly string _screenshotDir;

    private readonly GameSettings _settings;
    private readonly ProfileStore _profile;
    private readonly LiveServiceClient _liveService;
    private readonly TournamentManager _tournaments = new();
    private readonly PartyModeManager _party = new();
    private readonly PlatformSdkBridge _platform = new();
    private readonly AssetManager _assets = new();
    private readonly InputManager _input = new();
    private readonly AudioSynthEngine _audio = new();
    private readonly ParticleSystem _particles = new(2048);
    private readonly CameraFx _cameraFx = new();
    private readonly GameContext _ctx;
    private readonly IReadOnlyList<GameDescriptor> _catalog;

    private readonly HubRenderer _hubRenderer = new();
    private readonly MenuScreens _menuScreens = new();

    private RenderTexture2D _virtualCanvas;
    private RenderTexture2D _preview3DTarget;
    private AppScreen _screen = AppScreen.Hub;
    private IArcadeGame? _activeGame;
    private bool _isPaused;
    private int _pauseSelection;
    private float _appTime;
    private string _toastText = string.Empty;
    private float _toastTimer;
    private bool _shouldExit;

    private const float FixedStep = 1f / 120f;
    private float _accumulator;

    public LauncherApp(bool autoCaptureMode = false, string? screenshotDir = null)
    {
        _autoCaptureMode = autoCaptureMode;
        _screenshotDir = screenshotDir ?? ResolveScreenshotsDir();
        _settings = GameSettings.Load();
        _platform.ApplyHandheldAutoDetect(_settings);
        _profile = new ProfileStore();
        _liveService = new LiveServiceClient(_settings);
        _catalog = GameCatalog.CreateAll(includeMods: true);
        _ctx = new GameContext(_assets, _input, _audio, _particles, _cameraFx, _settings, _profile)
        {
            LiveService = _liveService,
            Tournaments = _tournaments
        };
    }

    public void Run()
    {
        bool isAndroid = OperatingSystem.IsAndroid();
        if (!isAndroid)
        {
            Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.Msaa4xHint);
            Raylib.InitWindow(InputManager.VirtualWidth, InputManager.VirtualHeight,
                "Game Machine v2.2 — 100+ Arcade Legends, Keyframe HD Sprites & Rollback Netplay | Syubadubin Studios");
        }
        else
        {
            Raylib.InitWindow(0, 0, "Game Machine");
        }

        Raylib.SetExitKey(KeyboardKey.Null);
        Raylib.SetTargetFPS(isAndroid ? Math.Min(_settings.TargetFps, 60) : _settings.TargetFps);

        if (!isAndroid && _settings.Fullscreen && !_autoCaptureMode)
            Raylib.ToggleFullscreen();

        _assets.LoadAll();
        _audio.Initialize(_settings, headlessQuiet: _autoCaptureMode);
        _audio.SetMood(MusicMood.HubLounge, 0.25f);

        if (!_autoCaptureMode && _settings.EnableOnlineSync)
            _ = _liveService.ProbeHealthAsync();

        _virtualCanvas = Raylib.LoadRenderTexture(InputManager.VirtualWidth, InputManager.VirtualHeight);
        Raylib.SetTextureFilter(_virtualCanvas.Texture, TextureFilter.Bilinear);

        _preview3DTarget = Raylib.LoadRenderTexture(460, 290);
        Raylib.SetTextureFilter(_preview3DTarget.Texture, TextureFilter.Bilinear);

        if (_autoCaptureMode)
        {
            RunAutomatedScreenshotTour();
            return;
        }

        while (!Raylib.WindowShouldClose() && !_shouldExit)
        {
            float rawDt = Math.Clamp(Raylib.GetFrameTime(), 0.0001f, 0.05f);
            _appTime += rawDt;
            if (_toastTimer > 0f) _toastTimer -= rawDt;

            _audio.UpdateMusicStream();

            Rectangle destRect = ComputePresentationRect();
            bool gameplayInputActive = _screen == AppScreen.Playing && !_isPaused && !_ctx.IsGameOver && !_ctx.IsVictory;
            _input.Update(_settings, destRect, gameplayInputActive);

            if (_input.ScreenshotPressed)
            {
                string saved = CaptureScreenshot($"gamemachine_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                if (!string.IsNullOrEmpty(saved)) ShowToast(Localization.T("toast.screenshot"));
            }

            UpdateCurrentScreen(rawDt);
            RenderFrame(destRect);
        }
    }

    private void UpdateCurrentScreen(float rawDt)
    {
        switch (_screen)
        {
            case AppScreen.Hub:
                HandleHubAction(_hubRenderer.Update(_ctx, _catalog, rawDt, _appTime));
                break;

            case AppScreen.Playing:
                UpdateGameplay(rawDt);
                break;

            case AppScreen.Netplay:
                if (_menuScreens.UpdateNetplayLobby(_ctx, out string? netGameId, out int netDelay, out bool forceLoopback))
                {
                    if (!string.IsNullOrEmpty(netGameId))
                    {
                        var desc = _catalog.FirstOrDefault(g => g.Id.Equals(netGameId, StringComparison.OrdinalIgnoreCase));
                        if (desc is not null)
                        {
                            StartRollbackNetplay(desc, netDelay, forceLoopback);
                            break;
                        }
                    }
                    _screen = AppScreen.Hub;
                }
                break;

            case AppScreen.Options:
                if (_menuScreens.UpdateOptions(_ctx, _settings, _audio, out bool saved))
                {
                    if (saved) ShowToast(Localization.T("opt.saved_toast"));
                    _screen = AppScreen.Hub;
                }
                break;

            case AppScreen.Tournaments:
                if (_menuScreens.UpdateTournaments(_ctx, _tournaments, out string? featuredId))
                {
                    if (!string.IsNullOrEmpty(featuredId))
                    {
                        var desc = _catalog.FirstOrDefault(g => g.Id.Equals(featuredId, StringComparison.OrdinalIgnoreCase));
                        if (desc is not null) { LaunchGame(desc, false); break; }
                    }
                    _screen = AppScreen.Hub;
                }
                break;

            case AppScreen.Skins:
                if (_menuScreens.UpdateSkinsStore(_ctx, _settings, out string? skinToast))
                    _screen = AppScreen.Hub;
                if (!string.IsNullOrEmpty(skinToast)) ShowToast(skinToast);
                break;

            case AppScreen.Leaderboards:
                if (_menuScreens.UpdateLeaderboards(_ctx))
                    _screen = AppScreen.Hub;
                break;

            case AppScreen.Achievements:
                if (_input.BackPressed || _input.ConfirmPressed || _input.MouseRightPressed ||
                    (_input.MouseLeftPressed && Raylib.CheckCollisionPointRec(_input.MousePos, MenuScreens.BackButtonRect)))
                {
                    _audio.PlaySfx(SfxId.UiBack);
                    _screen = AppScreen.Hub;
                }
                break;

            case AppScreen.Credits:
                if (_menuScreens.UpdateCredits(_ctx, rawDt))
                    _screen = AppScreen.Hub;
                break;
        }
    }

    private void HandleHubAction(HubAction action)
    {
        switch (action.Type)
        {
            case HubActionType.LaunchGame when action.SelectedGame is not null:
                _party.Cancel();
                LaunchGame(action.SelectedGame, action.TwoPlayer);
                break;
            case HubActionType.StartPartyMode:
                string firstId = _party.StartParty(action.TwoPlayer);
                var firstGame = _catalog.First(g => g.Id == firstId);
                LaunchGame(firstGame, action.TwoPlayer);
                ShowToast($"{_party.PlaylistTitle}: ROUND 1/{_party.TotalRounds} — {firstGame.Title}");
                break;
            case HubActionType.OpenSkinsStore:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Skins;
                break;
            case HubActionType.OpenNetplay:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Netplay;
                break;
            case HubActionType.OpenOptions:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Options;
                break;
            case HubActionType.OpenLeaderboards:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Leaderboards;
                break;
            case HubActionType.OpenTournaments:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Tournaments;
                break;
            case HubActionType.OpenAchievements:
                _audio.PlaySfx(SfxId.UiConfirm);
                _screen = AppScreen.Achievements;
                break;
            case HubActionType.OpenCredits:
                _audio.PlaySfx(SfxId.UiConfirm);
                _menuScreens.ResetCreditsScroll();
                _screen = AppScreen.Credits;
                break;
            case HubActionType.ToggleLanguage:
                _settings.Language = _settings.Language == AppLanguage.English ? AppLanguage.Indonesian : AppLanguage.English;
                _settings.Save();
                _audio.PlaySfx(SfxId.UiHover, 1.15f);
                break;
            case HubActionType.ExitApp:
                _shouldExit = true;
                break;
        }
    }

    private void StartRollbackNetplay(GameDescriptor desc, int inputDelay, bool forceLoopback)
    {
        _party.Cancel();
        if (forceLoopback || !_liveService.IsSignalRConnected)
        {
            var tk = _liveService.StartNetplayLocal(desc.Id, inputDelay);
            ShowToast($"ROLLBACK NETPLAY (SIM) · {tk.RoomCode} · {inputDelay}f DELAY");
        }
        else
        {
            var tk = _liveService.StartNetplayLocal(desc.Id, inputDelay);
            _ = _liveService.StartNetplayAsync(desc.Id, _settings.PlayerName, loopbackFallback: false, inputDelayFrames: inputDelay);
            ShowToast($"ROLLBACK NETPLAY LIVE · {tk.RoomCode} · {inputDelay}f DELAY");
        }
        LaunchGame(desc, twoPlayer: true);
    }

    private void LaunchGame(GameDescriptor desc, bool twoPlayer)
    {
        _audio.PlaySfx(SfxId.CoinInsert);
        _ctx.TwoPlayerMode = twoPlayer && desc.SupportsTwoPlayer;
        _activeGame = desc.Factory();
        _activeGame.Start(_ctx);
        _profile.RecordGameLaunch(desc);
        _isPaused = false;
        _pauseSelection = 0;
        _accumulator = 0f;
        _screen = AppScreen.Playing;
    }

    private void UpdateGameplay(float rawDt)
    {
        if (_activeGame is null) { _screen = AppScreen.Hub; return; }

        if (_ctx.IsGameOver || _ctx.IsVictory)
        {
            bool restartTapped = _input.MouseLeftPressed && Raylib.CheckCollisionPointRec(_input.MousePos, new Rectangle(414, 488, 214, 52));
            bool hubTapped = _input.MouseLeftPressed && Raylib.CheckCollisionPointRec(_input.MousePos, new Rectangle(652, 488, 214, 52));

            if (_input.ConfirmPressed || restartTapped)
            {
                if (_party.IsActive)
                {
                    string? nextId = _party.CompleteRoundAndAdvance(_ctx.Score, _profile, out int partyBonus);
                    if (nextId is not null)
                    {
                        var nextGame = _catalog.First(g => g.Id == nextId);
                        LaunchGame(nextGame, _party.TwoPlayerParty);
                        ShowToast($"{_party.PlaylistTitle}: ROUND {_party.RoundIndex + 1}/{_party.TotalRounds} — {nextGame.Title}");
                        return;
                    }
                    ShowToast($"PARTY CHAMPION! +{_party.CumulativePartyScore:N0} PTS · +{partyBonus} TOKENS!");
                    ReturnToHub();
                    return;
                }
                _audio.PlaySfx(SfxId.CoinInsert);
                _activeGame.Start(_ctx);
                return;
            }
            if (_input.BackPressed || hubTapped) { _party.Cancel(); ReturnToHub(); return; }
            _particles.Update(rawDt);
            return;
        }

        if (_input.PausePressed)
        {
            _isPaused = !_isPaused;
            _pauseSelection = 0;
            _audio.PlaySfx(_isPaused ? SfxId.UiBack : SfxId.UiConfirm);
            return;
        }

        if (_isPaused)
        {
            if (_input.P1.UpPressed) { _pauseSelection = (_pauseSelection + 2) % 3; _audio.PlaySfx(SfxId.UiHover); }
            if (_input.P1.DownPressed) { _pauseSelection = (_pauseSelection + 1) % 3; _audio.PlaySfx(SfxId.UiHover); }
            int clickedPauseIdx = -1;
            if (_input.MouseLeftPressed)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (Raylib.CheckCollisionPointRec(_input.MousePos, new Rectangle(480, 286 + i * 72, 320, 52)))
                    {
                        clickedPauseIdx = i;
                        _pauseSelection = i;
                        break;
                    }
                }
            }
            if (_input.ConfirmPressed || clickedPauseIdx >= 0)
            {
                _audio.PlaySfx(SfxId.UiConfirm);
                if (_pauseSelection == 0) _isPaused = false;
                else if (_pauseSelection == 1) { _activeGame.Start(_ctx); _isPaused = false; }
                else ReturnToHub();
            }
            return;
        }

        float scaledDt = _cameraFx.Update(rawDt, _settings.ScreenShakeScale);
        _accumulator = MathF.Min(_accumulator + scaledDt, 0.08f);
        while (_accumulator >= FixedStep)
        {
            if (_liveService.Netplay.IsActive)
            {
                _liveService.TickNetplayFrame(_input.P1, out var remoteP2, (uint)_ctx.Score);
                _input.ApplyRemotePlayer2Input(remoteP2);
                _liveService.Netplay.ConsumeRollback((_, _, _) => { });
            }
            _ctx.TickSession(FixedStep);
            _activeGame.Update(_ctx, FixedStep);
            _particles.Update(FixedStep);
            _accumulator -= FixedStep;
        }
    }

    private void ReturnToHub()
    {
        _liveService.StopNetplay();
        _activeGame = null;
        _isPaused = false;
        _screen = AppScreen.Hub;
        _audio.SetMood(MusicMood.HubLounge, 0.25f);
        _audio.PlaySfx(SfxId.UiBack);
    }

    private void RenderFrame(Rectangle destRect)
    {
        if (_screen == AppScreen.Hub)
            _hubRenderer.Render3DPreviewTexture(_ctx, _catalog, _preview3DTarget, _appTime);
        else if (_screen == AppScreen.Netplay)
            _hubRenderer.Render3DPreviewTexture(_ctx, _catalog, _preview3DTarget, _appTime, _menuScreens.SelectedNetplayModel(_catalog), Palette.PhosphorMint);
        else if (_screen == AppScreen.Tournaments)
            _hubRenderer.Render3DPreviewTexture(_ctx, _catalog, _preview3DTarget, _appTime, "trophy_cup", Palette.MarqueeAmber);
        else if (_screen == AppScreen.Skins)
            _hubRenderer.Render3DPreviewTexture(_ctx, _catalog, _preview3DTarget, _appTime, "arcade_cabinet", _menuScreens.SelectedSkin.PrimaryAccent);
        else if (_screen == AppScreen.Credits)
            _hubRenderer.Render3DPreviewTexture(_ctx, _catalog, _preview3DTarget, _appTime, "arcade_coin_emblem", Palette.MarqueeAmber);

        Raylib.BeginTextureMode(_virtualCanvas);
        Raylib.ClearBackground(Palette.CabinetVoid);

        switch (_screen)
        {
            case AppScreen.Hub:
                _hubRenderer.Render(_ctx, _catalog, _preview3DTarget, _appTime);
                break;

            case AppScreen.Playing when _activeGame is not null:
                var cam2D = new Camera2D { Offset = _cameraFx.ShakeOffset, Zoom = 1f };
                if (_activeGame.Descriptor.Is3D)
                {
                    _activeGame.Render(_ctx);
                }
                else
                {
                    Raylib.BeginMode2D(cam2D);
                    _activeGame.Render(_ctx);
                    Raylib.EndMode2D();
                }
                _cameraFx.DrawFlashOverlay(InputManager.VirtualWidth, InputManager.VirtualHeight);
                GameHudRenderer.DrawGameplayHud(_ctx, _activeGame, _appTime);
                if (_settings.UiProfile == PlatformUiProfile.TouchOverlay)
                    DrawTouchControlsOverlay();
                if (_isPaused) GameHudRenderer.DrawPauseOverlay(_ctx, _pauseSelection, _appTime);
                else if (_ctx.IsGameOver || _ctx.IsVictory) GameHudRenderer.DrawEndOverlay(_ctx, _activeGame, _appTime);
                break;

            case AppScreen.Options:
                _menuScreens.RenderOptions(_ctx, _settings, _appTime);
                break;

            case AppScreen.Netplay:
                _menuScreens.RenderNetplayLobby(_ctx, _catalog, _preview3DTarget, _appTime);
                break;

            case AppScreen.Skins:
                _menuScreens.RenderSkinsStore(_ctx, _settings, _preview3DTarget, _appTime);
                break;

            case AppScreen.Tournaments:
                _menuScreens.RenderTournaments(_ctx, _tournaments, _catalog, _preview3DTarget, _appTime);
                break;

            case AppScreen.Leaderboards:
                _menuScreens.RenderLeaderboards(_ctx, _catalog, _appTime);
                break;

            case AppScreen.Achievements:
                _menuScreens.RenderAchievements(_ctx, _appTime);
                break;

            case AppScreen.Credits:
                _menuScreens.RenderCredits(_ctx, _preview3DTarget, _appTime);
                break;
        }

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
        {
            float alpha = MathF.Min(1f, _toastTimer * 2f);
            Rectangle tr = new(440, 62, 400, 38);
            DrawHelpers.DrawPanel(tr, Palette.WithAlphaF(Palette.CabinetIndigo, 0.94f * alpha),
                Palette.WithAlphaF(Palette.PhosphorMint, alpha), 0.25f, 1.8f);
            DrawHelpers.DrawCenteredText(_assets.BodyBoldFont, _toastText, 640, 72, 17, 0.6f, Palette.WithAlphaF(Palette.WarmIvory, alpha));
        }

        Raylib.EndTextureMode();

        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);

        Rectangle src = new(0, 0, _virtualCanvas.Texture.Width, -_virtualCanvas.Texture.Height);
        bool useShader = _assets.HasPostShader && (_settings.EnableBloom || _settings.EnableCrtOverlay || _settings.ShaderPack != ShaderPackId.CandyHdr);
        if (useShader)
        {
            _assets.UpdatePostShaderUniforms(
                new Vector2(InputManager.VirtualWidth, InputManager.VirtualHeight),
                _appTime, _settings.EnableBloom, _settings.EnableCrtOverlay, _settings.ShaderPack);
            Raylib.BeginShaderMode(_assets.PostShader);
            Raylib.DrawTexturePro(_virtualCanvas.Texture, src, destRect, Vector2.Zero, 0f, Color.White);
            Raylib.EndShaderMode();
        }
        else
        {
            Raylib.DrawTexturePro(_virtualCanvas.Texture, src, destRect, Vector2.Zero, 0f, Color.White);
        }

        Raylib.EndDrawing();
    }

    private void DrawTouchControlsOverlay()
    {
        // High-Craft Multi-Touch Virtual Arcade Controller (Android / Tablet / TouchOverlay profile)
        Color padBg = Palette.WithAlpha(Palette.CabinetIndigo, 118);

        // Top-right clickable PAUSE pill
        DrawHelpers.DrawPanel(InputManager.TouchPauseRect, Palette.WithAlpha(Palette.CabinetIndigo, 185),
            Palette.WithAlpha(Palette.MarqueeAmber, 210), 0.35f, 1.5f);
        DrawHelpers.DrawCenteredText(_assets.MonoFont, "|| PAUSE",
            InputManager.TouchPauseRect.X + InputManager.TouchPauseRect.Width * 0.5f,
            InputManager.TouchPauseRect.Y + 9f, 13.5f, 0.5f, Palette.WarmIvory);

        // Left Analog Arcade Stick with live thumb knob
        Vector2 sc = InputManager.TouchStickCenter;
        float sr = InputManager.TouchStickRadius;
        Raylib.DrawCircleV(sc, sr, padBg);
        Raylib.DrawCircleLines((int)sc.X, (int)sc.Y, sr, Palette.WithAlpha(Palette.MarqueeAmber, 165));
        Raylib.DrawCircleLines((int)sc.X, (int)sc.Y, sr * 0.52f, Palette.WithAlpha(Palette.WarmIvory, 55));
        // Subtle 4-way directional ticks
        Raylib.DrawTriangle(sc + new Vector2(0, -sr + 8), sc + new Vector2(-7, -sr + 19), sc + new Vector2(7, -sr + 19), Palette.WithAlpha(Palette.WarmIvory, 95));
        Raylib.DrawTriangle(sc + new Vector2(0, sr - 8), sc + new Vector2(7, sr - 19), sc + new Vector2(-7, sr - 19), Palette.WithAlpha(Palette.WarmIvory, 95));
        Raylib.DrawTriangle(sc + new Vector2(-sr + 8, 0), sc + new Vector2(-sr + 19, 7), sc + new Vector2(-sr + 19, -7), Palette.WithAlpha(Palette.WarmIvory, 95));
        Raylib.DrawTriangle(sc + new Vector2(sr - 8, 0), sc + new Vector2(sr - 19, -7), sc + new Vector2(sr - 19, 7), Palette.WithAlpha(Palette.WarmIvory, 95));

        Vector2 knob = sc + _input.VirtualStickOffset * (sr * 0.52f);
        bool stickActive = _input.VirtualStickOffset.LengthSquared() > 0.01f;
        Raylib.DrawCircleV(knob, 30f, Palette.WithAlpha(stickActive ? Palette.MarqueeAmber : Palette.PanelElevated, stickActive ? (byte)205 : (byte)185));
        Raylib.DrawCircleLines((int)knob.X, (int)knob.Y, 30f, stickActive ? Palette.WarmIvory : Palette.MarqueeAmber);
        Raylib.DrawCircleV(knob + new Vector2(-7f, -7f), 7f, Palette.WithAlpha(Palette.WarmIvory, 75));

        // Right 4-Button Candy-Cabinet Action Diamond
        void DrawActionBtn(Vector2 center, float radius, string label, Color col, bool active, bool highlight = false)
        {
            byte fillA = active ? (byte)185 : (highlight ? (byte)95 : (byte)120);
            Raylib.DrawCircleV(center, radius, Palette.WithAlpha(active ? col : Palette.CabinetIndigo, fillA));
            Raylib.DrawCircleLines((int)center.X, (int)center.Y, radius, active ? Palette.WarmIvory : col);
            Raylib.DrawCircleLines((int)center.X, (int)center.Y, radius - 4f, Palette.WithAlpha(col, active ? (byte)230 : (byte)110));
            DrawHelpers.DrawCenteredText(_assets.DisplayFont, label, center.X, center.Y - 10f, radius >= 46f ? 22f : 17f, 0.8f,
                active ? Palette.CabinetVoid : col);
        }

        DrawActionBtn(InputManager.TouchAtkCenter,  InputManager.TouchAtkRadius,  "ATK",  Palette.CandyRed,       _input.VirtualAtkDown);
        DrawActionBtn(InputManager.TouchAltCenter,  InputManager.TouchAltRadius,  "JUMP", Palette.ElectricCobalt, _input.VirtualAltDown);
        DrawActionBtn(InputManager.TouchDashCenter, InputManager.TouchDashRadius, "DASH", Palette.PhosphorMint,   _input.VirtualDashDown, _ctx.IsDashReady);
        DrawActionBtn(InputManager.TouchUltCenter,  InputManager.TouchUltRadius,  "ULT",  Palette.MarqueeAmber,   _input.VirtualUltDown,  _ctx.IsUltimateReady);
    }

    private void RunAutomatedScreenshotTour()
    {
        Directory.CreateDirectory(_screenshotDir);
        Rectangle dest = ComputePresentationRect();

        void RenderAndSave(string filename, int warmFrames = 16)
        {
            for (int f = 0; f < warmFrames; f++)
            {
                _appTime += 0.035f;
                if (_screen == AppScreen.Playing && _activeGame is not null)
                {
                    if (_liveService.Netplay.IsActive)
                    {
                        _liveService.TickNetplayFrame(_input.P1, out var remoteP2, (uint)_ctx.Score);
                        _input.ApplyRemotePlayer2Input(remoteP2);
                    }
                    _ctx.TickSession(0.025f);
                    _activeGame.Update(_ctx, 0.025f);
                    _particles.Update(0.025f);
                }
                RenderFrame(dest);
            }
            CaptureScreenshot(filename);
        }

        // 1. Updated 100-Game Hub (English)
        _settings.Language = AppLanguage.English;
        _settings.UiProfile = PlatformUiProfile.Desktop;
        _settings.ShaderPack = ShaderPackId.CandyHdr;
        Localization.Current = AppLanguage.English;
        _screen = AppScreen.Hub;
        _hubRenderer.SelectById(_catalog, "neon-muncher", _settings);
        RenderAndSave("01-hub-launcher.png", 16);

        // 2. Hub selecting Sunset Horizon 3D
        _hubRenderer.SelectById(_catalog, "sunset-horizon-3d", _settings);
        RenderAndSave("02-hub-3d-showcase.png", 16);

        // 3. Expanded Machine Options (Shader Packs, Handheld Mode, KB/Mouse Default, Gamepad, Online Sync)
        _screen = AppScreen.Options;
        RenderAndSave("03-options-controls.png", 10);

        // 4. Esports Tournaments & Seasonal Events (with Blender 3D Golden Trophy Cup!)
        _screen = AppScreen.Tournaments;
        RenderAndSave("09-tournaments-3d-trophy.png", 16);

        // 5. Community Mods Category Tab showcase
        _screen = AppScreen.Hub;
        _hubRenderer.SelectCategory(_catalog, GameCategory.Mods, _settings);
        RenderAndSave("13-mods-workshop.png", 16);

        // 6. Gameplay: Canyon Rally 3D (NEW Blender rally_4x4.glb!)
        LaunchGame(_catalog.First(g => g.Id == "canyon-rally-3d"), false);
        _ctx.UltimateCharge = 100f;
        RenderAndSave("10-game-canyon-rally-3d.png", 36);

        // 7. Gameplay: Afterburn Strike 3D (NEW Blender starfighter_3d.glb!)
        LaunchGame(_catalog.First(g => g.Id == "afterburn-strike-3d"), false);
        _ctx.AddScore(2800, new Vector2(640, 290));
        RenderAndSave("11-game-afterburn-strike-3d.png", 36);

        // 8. Gameplay: Prism Pyramid (NEW Isometric Q*Bert Reborn!)
        LaunchGame(_catalog.First(g => g.Id == "prism-pyramid"), false);
        _ctx.AddScore(1920, new Vector2(640, 260));
        RenderAndSave("12-game-prism-pyramid.png", 20);

        // 9. Cabinet Skins & DLC Store showcase
        _screen = AppScreen.Skins;
        RenderAndSave("14-skins-dlc-store.png", 14);

        // 10. Global / Country / Friends / Seasonal Leaderboards
        _screen = AppScreen.Leaderboards;
        RenderAndSave("15-leaderboards-scoped.png", 10);

        // 11. NEW v2.0: Online Rollback Netplay Lobby (with Blender 3D Cyber Samurai!)
        _screen = AppScreen.Netplay;
        RenderAndSave("16-netplay-rollback-lobby.png", 18);

        // 12. NEW v2.0: Live 3D Cyber Dojo (Blender cyber_samurai.glb) + Active Rollback Netplay HUD!
        _liveService.StartNetplayLocal("cyber-dojo-3d", inputDelayFrames: 2, roomCodeOverride: "SYB-2026");
        LaunchGame(_catalog.First(g => g.Id == "cyber-dojo-3d"), true);
        _ctx.AddScore(4250, new Vector2(640, 260));
        _ctx.UltimateCharge = 100f;
        RenderAndSave("17-game-cyber-dojo-3d-netplay.png", 28);
        _liveService.StopNetplay();

        // 13. NEW v2.0: About & Cinematic Scrolling Credits (with live spinning 3D Golden Coin Emblem!)
        _screen = AppScreen.Credits;
        _menuScreens.ResetCreditsScroll(initialScroll: 455f);
        RenderAndSave("18-about-scrolling-credits.png", 18);

        // 14. Upgraded HD 2D Sprite Gameplay Showcases!
        LaunchGame(_catalog.First(g => g.Id == "neon-muncher"), false);
        RenderAndSave("04-game-neon-muncher.png", 24);

        LaunchGame(_catalog.First(g => g.Id == "metro-brawlers"), true);
        _ctx.AddScore(2450, new Vector2(540, 440));
        RenderAndSave("19-game-metro-brawlers-hd2d.png", 34);

        LaunchGame(_catalog.First(g => g.Id == "ronin-clash"), true);
        _ctx.AddScore(3100, new Vector2(640, 400));
        RenderAndSave("20-game-ronin-clash-hd2d.png", 26);

        LaunchGame(_catalog.First(g => g.Id == "chrome-commando"), false);
        _ctx.AddScore(1850, new Vector2(420, 460));
        RenderAndSave("21-game-chrome-commando-hd2d.png", 44);

        LaunchGame(_catalog.First(g => g.Id == "bistro-blitz"), false);
        _ctx.AddScore(1620, new Vector2(640, 420));
        RenderAndSave("22-game-bistro-blitz-hd2d.png", 26);

        // 14b. Remade Classic HD Sprites (Starfighter/Alien Drones & Cyber-Frog/Hover-Cars) + Android Multi-Touch Showcases!
        LaunchGame(_catalog.First(g => g.Id == "star-vanguard"), false);
        _ctx.AddScore(3400, new Vector2(640, 320));
        RenderAndSave("23-game-star-vanguard-hd.png", 32);

        LaunchGame(_catalog.First(g => g.Id == "skyline-crossing"), false);
        _ctx.AddScore(1450, new Vector2(640, 420));
        RenderAndSave("24-game-skyline-crossing-hd.png", 26);

        _settings.UiProfile = PlatformUiProfile.TouchOverlay;
        LaunchGame(_catalog.First(g => g.Id == "metro-brawlers"), false);
        _ctx.AddScore(2950, new Vector2(540, 440));
        _ctx.UltimateCharge = 100f;
        RenderAndSave("25-android-touch-metro-brawlers.png", 30);

        LaunchGame(_catalog.First(g => g.Id == "sunset-horizon-3d"), false);
        _ctx.AddScore(4120, new Vector2(640, 300));
        _ctx.UltimateCharge = 100f;
        RenderAndSave("26-android-touch-sunset-horizon-3d.png", 36);
        _settings.UiProfile = PlatformUiProfile.Desktop;

        // 15. Bahasa Indonesia 100-Game Hub
        _screen = AppScreen.Hub;
        _settings.Language = AppLanguage.Indonesian;
        Localization.Current = AppLanguage.Indonesian;
        _hubRenderer.SelectById(_catalog, "metro-brawlers", _settings);
        RenderAndSave("08-hub-indonesian.png", 16);
    }

    private string CaptureScreenshot(string fileName)
    {
        try
        {
            Directory.CreateDirectory(_screenshotDir);
            string path = Path.Combine(_screenshotDir, fileName);
            Image img = Raylib.LoadImageFromScreen();
            Raylib.ExportImage(img, path);
            Raylib.UnloadImage(img);
            return path;
        }
        catch { return string.Empty; }
    }

    private void ShowToast(string text) { _toastText = text; _toastTimer = 2.6f; }

    private static Rectangle ComputePresentationRect()
    {
        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();
        float targetAspect = (float)InputManager.VirtualWidth / InputManager.VirtualHeight;
        float curAspect = (float)sw / Math.Max(1, sh);
        if (curAspect > targetAspect)
        {
            float w = sh * targetAspect;
            return new Rectangle((sw - w) * 0.5f, 0f, w, sh);
        }
        float h = sw / targetAspect;
        return new Rectangle(0f, (sh - h) * 0.5f, sw, h);
    }

    private static string ResolveScreenshotsDir()
    {
        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6; i++)
        {
            string probe = Path.Combine(dir, "docs", "screenshots");
            if (Directory.Exists(probe)) return probe;
            if (File.Exists(Path.Combine(dir, "GameMachine.sln"))) { Directory.CreateDirectory(probe); return probe; }
            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }
        return Path.Combine(AppContext.BaseDirectory, "screenshots");
    }

    public void Dispose()
    {
        _liveService.Dispose();
        if (_virtualCanvas.Id != 0) Raylib.UnloadRenderTexture(_virtualCanvas);
        if (_preview3DTarget.Id != 0) Raylib.UnloadRenderTexture(_preview3DTarget);
        _assets.Dispose();
        _audio.Dispose();
        if (Raylib.IsWindowReady()) Raylib.CloseWindow();
    }
}
