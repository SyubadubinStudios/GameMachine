using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Launcher.Screens;

/// <summary>
/// Renders and updates Machine Options (Keyboard/Mouse default + Gamepad + Shader Packs + Handheld Profile + Online Sync),
/// Esports Tournaments &amp; Seasonal Events (with Blender 3D Golden Trophy Cup), Leaderboards, Achievements, and Credits.
/// </summary>
public sealed class MenuScreens
{
    private int _optCursor;
    private int _tourCursor;
    private int _skinCursor;
    private int _netCursor;
    private int _netDelay = 2;
    private bool _netForceLoopback;
    private float _creditsScrollY;
    private bool _creditsPaused;
    private float _creditsSpeedMult = 1f;
    private int _lbScopeIdx; // 0=Global, 1=Country (ID), 2=Friends, 3=Seasonal S01
    private const int OptRows = 15; // 14 settings + Save button

    private enum CreditLineKind { Spacer, Title, Section, Spotlight, Role, Name, Detail, Divider, Finale }
    private readonly record struct CreditLine(CreditLineKind Kind, string En, string Id);

    private static readonly CreditLine[] CreditScript =
    {
        new(CreditLineKind.Title,     "GAME MACHINE", "GAME MACHINE"),
        new(CreditLineKind.Detail,    "ULTIMATE ARCADE REBORN COLLECTION · v2.2.0", "KOLEKSI ARCADE REBORN TERBAIK · v2.2.0"),
        new(CreditLineKind.Detail,    "\"100 Arcade Legends. One Machine. Endless Fun.\"", "\"100 Legenda Arcade. Satu Mesin. Keseruan Tanpa Batas.\""),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "CREATED & DIRECTED BY", "DICIPTAKAN & DISUTRADARAI OLEH"),
        new(CreditLineKind.Spotlight, "ARIANA MISCHA FADHILA", "ARIANA MISCHA FADHILA"),
        new(CreditLineKind.Name,      "SYUBADUBIN STUDIOS", "SYUBADUBIN STUDIOS"),
        new(CreditLineKind.Detail,    "Lead Creator · Vision · Game Direction & Publishing", "Kreator Utama · Visi · Arahan Game & Penerbitan"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "ARCADE LIBRARY & GAMEPLAY ENGINEERING", "KOLEKSI ARCADE & REKAYASA GAMEPLAY"),
        new(CreditLineKind.Role,      "100 BUILT-IN ORIGINAL GAMES · 24 ENGINES", "100 GAME ORISINAL BAWAAN · 24 ENGINE"),
        new(CreditLineKind.Name,      "30 Classic · 15 Beat'em Up · 15 Fighting", "30 Klasik · 15 Beat'em Up · 15 Pertarungan"),
        new(CreditLineKind.Name,      "15 Run & Gun · 13 Racing 3D · 12 Light Gun 3D", "15 Run & Gun · 13 Balapan 3D · 12 Tembak 3D"),
        new(CreditLineKind.Detail,    "Deterministic 120Hz Fixed-Timestep · Zero-Alloc VFX Pools", "Simulasi Deterministik 120Hz · Pool VFX Tanpa Alokasi"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "ONLINE ROLLBACK NETPLAY & CLOUD STACK", "NETPLAY ROLLBACK ONLINE & CLOUD"),
        new(CreditLineKind.Role,      "GGPO-STYLE DETERMINISTIC ROLLBACK NETCODE", "NETCODE ROLLBACK DETERMINISTIK ALA GGPO"),
        new(CreditLineKind.Name,      "128-Frame Ring Buffer · 12-Byte Input Packets", "Ring Buffer 128-Frame · Paket Input 12-Byte"),
        new(CreditLineKind.Name,      "SignalR Frame Relay · Microsoft Orleans 10", "Relay Frame SignalR · Microsoft Orleans 10"),
        new(CreditLineKind.Name,      "EF Core 10 (PostgreSQL/SQLite) · Redis · OpenTelemetry", "EF Core 10 (PostgreSQL/SQLite) · Redis · OpenTelemetry"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "3D MODELING & VISUAL PIPELINE", "MODELING 3D & PIPELINE VISUAL"),
        new(CreditLineKind.Role,      "12 BESPOKE BLENDER 3D MODELS (.GLB)", "12 MODEL 3D BLENDER KUSTOM (.GLB)"),
        new(CreditLineKind.Name,      "Cyber Samurai · Hover Dreadnought MK-IX · Mecha-Rex", "Cyber Samurai · Hover Dreadnought MK-IX · Mecha-Rex"),
        new(CreditLineKind.Name,      "Syubadubin Coin Emblem · Retro Supercar · GT Racer", "Emblem Koin Syubadubin · Supercar Retro · GT Racer"),
        new(CreditLineKind.Name,      "Rally 4x4 · Starfighter · Cyber Fighter · Mech Drone", "Reli 4x4 · Pesawat Tempur · Cyber Fighter · Mech Drone"),
        new(CreditLineKind.Name,      "Golden Championship Trophy · Candy Arcade Cabinet", "Piala Emas Kejuaraan · Kabinet Arcade Candy"),
        new(CreditLineKind.Role,      "15 BESPOKE 2D ARTWORKS & APP ICON", "15 ARTWORK 2D KUSTOM & IKON APLIKASI"),
        new(CreditLineKind.Name,      "Rodin MCP Artwork Suite · Midnight Candy Cabinet UI", "Suite Artwork Rodin MCP · UI Midnight Candy Cabinet"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "AUDIO SYNTHESIS & SHADER PACKS", "SINTESIS AUDIO & PAKET SHADER"),
        new(CreditLineKind.Role,      "PROCEDURAL FM & CHIPTUNE SYNTHWAVE ENGINE", "ENGINE SYNTHWAVE FM & CHIPTUNE PROSEDURAL"),
        new(CreditLineKind.Name,      "5 Community GLSL Shaders + 3-Point Lit3D Shader", "5 Shader GLSL Komunitas + Shader Lit3D 3-Arah"),
        new(CreditLineKind.Detail,    "Candy HDR · Arcade CRT · Neon Synthwave · Emerald · Amber", "Candy HDR · Arcade CRT · Neon Synthwave · Emerald · Amber"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "COMMUNITY MODDING ECOSYSTEM", "EKOSISTEM MOD KOMUNITAS"),
        new(CreditLineKind.Role,      "5 OFFICIAL MODS · ZERO-RECOMPILE JSON SDK", "5 MOD RESMI · SDK JSON TANPA KOMPILASI ULANG"),
        new(CreditLineKind.Name,      "Syubadubin Hyper Swarm · Midnight Autobahn 3D", "Syubadubin Hyper Swarm · Midnight Autobahn 3D"),
        new(CreditLineKind.Name,      "Cyber Brick Fever · Graviton Zenith DX · Neon Precinct Zero", "Cyber Brick Fever · Graviton Zenith DX · Neon Precinct Zero"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "MULTI-PLATFORM & OPEN-SOURCE TECH", "TEKNOLOGI MULTI-PLATFORM & OPEN-SOURCE"),
        new(CreditLineKind.Name,      ".NET 10 · Raylib-cs 7.0.2 · OpenGL 3.3 · Blender 5", ".NET 10 · Raylib-cs 7.0.2 · OpenGL 3.3 · Blender 5"),
        new(CreditLineKind.Detail,    "Windows x64 · Linux & Steam Deck · macOS Apple Silicon & Intel", "Windows x64 · Linux & Steam Deck · macOS Apple Silicon & Intel"),
        new(CreditLineKind.Divider,   "", ""),

        new(CreditLineKind.Section,   "SPECIAL THANKS", "TERIMA KASIH KHUSUS"),
        new(CreditLineKind.Name,      "Every Arcade Player, High-Score Chaser & Mod Creator", "Seluruh Pemain Arcade, Pengejar Skor & Kreator Mod"),
        new(CreditLineKind.Name,      "Family, Friends & Supporters of Syubadubin Studios", "Keluarga, Sahabat & Pendukung Syubadubin Studios"),
        new(CreditLineKind.Spacer,    "", ""),
        new(CreditLineKind.Finale,    "THANK YOU FOR PLAYING!", "TERIMA KASIH SUDAH BERMAIN!"),
        new(CreditLineKind.Detail,    "INSERT COIN TO CONTINUE THE LEGEND · SYUBADUBIN STUDIOS", "MASUKKAN KOIN UNTUK MELANJUTKAN LEGENDA · SYUBADUBIN STUDIOS"),
    };

    private static readonly (float X, float Y, float Speed, float Size)[] CreditStars = BuildCreditStars();

    private static (float X, float Y, float Speed, float Size)[] BuildCreditStars()
    {
        var arr = new (float, float, float, float)[72];
        uint seed = 0x59B02026u;
        for (int i = 0; i < arr.Length; i++)
        {
            seed = seed * 1664525u + 1013904223u;
            float x = (seed & 0xFFFF) / 65535f;
            seed = seed * 1664525u + 1013904223u;
            float y = (seed & 0xFFFF) / 65535f;
            float sp = 14f + (i % 4) * 12f;
            float sz = 1.0f + (i % 3) * 0.7f;
            arr[i] = (x, y, sp, sz);
        }
        return arr;
    }

    public static readonly Rectangle BackButtonRect = new(20, 16, 114, 36);

    private static bool IsBackTapped(InputManager inp) =>
        inp.MouseLeftPressed && Raylib.CheckCollisionPointRec(inp.MousePos, BackButtonRect);

    public void ResetCreditsScroll(float initialScroll = 0f)
    {
        _creditsScrollY = initialScroll;
        _creditsPaused = false;
        _creditsSpeedMult = 1f;
    }

    public bool UpdateCredits(GameContext ctx, float dt)
    {
        var inp = ctx.Input;
        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp))
        {
            ctx.Audio.PlaySfx(SfxId.UiBack);
            return true;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.P))
        {
            _creditsPaused = !_creditsPaused;
            ctx.Audio.PlaySfx(SfxId.UiHover, _creditsPaused ? 0.85f : 1.15f);
        }
        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            _creditsScrollY = 0f;
            _creditsPaused = false;
            ctx.Audio.PlaySfx(SfxId.UiHover, 1.25f);
        }

        // Clickable mini playback controls in cinema bar
        if (inp.MouseLeftPressed)
        {
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(1086, 98, 134, 24)))
            {
                _creditsPaused = !_creditsPaused;
                ctx.Audio.PlaySfx(SfxId.UiHover);
            }
        }

        bool fast = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S);
        bool rewind = Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W);

        _creditsSpeedMult = rewind ? -2.6f : (fast ? 3.2f : (_creditsPaused ? 0f : 1f));

        float totalH = ComputeCreditsTotalHeight();
        float maxScroll = totalH + 560f;
        _creditsScrollY += dt * 46f * _creditsSpeedMult;
        if (inp.MouseWheel != 0f)
            _creditsScrollY -= inp.MouseWheel * 42f;

        if (_creditsScrollY > maxScroll) _creditsScrollY = 0f;
        if (_creditsScrollY < 0f) _creditsScrollY = rewind ? maxScroll : 0f;
        return false;
    }

    private static float ComputeCreditsTotalHeight()
    {
        float h = 0f;
        for (int i = 0; i < CreditScript.Length; i++)
            h += GetCreditLineHeight(CreditScript[i].Kind);
        return h;
    }

    private static float GetCreditLineHeight(CreditLineKind k) => k switch
    {
        CreditLineKind.Title => 54f,
        CreditLineKind.Section => 42f,
        CreditLineKind.Spotlight => 78f,
        CreditLineKind.Role => 28f,
        CreditLineKind.Name => 30f,
        CreditLineKind.Detail => 25f,
        CreditLineKind.Divider => 30f,
        CreditLineKind.Finale => 52f,
        _ => 26f
    };

    private static readonly string[] FeaturedNetplayGameIds =
    {
        "cyber-dojo-3d",
        "poly-fighters-3d",
        "metro-brawlers",
        "chrome-commando",
        "hyper-duelist",
        "hyper-disc"
    };

    public CabinetSkin SelectedSkin => CabinetSkins.All[_skinCursor];

    public string SelectedNetplayModel(IReadOnlyList<GameDescriptor> catalog)
    {
        string id = FeaturedNetplayGameIds[_netCursor];
        return catalog.FirstOrDefault(g => g.Id == id)?.ModelKey ?? "cyber_samurai";
    }

    public bool UpdateNetplayLobby(GameContext ctx, out string? launchGameId, out int inputDelayFrames, out bool forceLoopback)
    {
        launchGameId = null;
        inputDelayFrames = _netDelay;
        forceLoopback = _netForceLoopback;
        var inp = ctx.Input;
        int n = FeaturedNetplayGameIds.Length;

        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp)) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
        if (inp.P1.LeftPressed && _netCursor % 2 == 1) { _netCursor--; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.RightPressed && _netCursor % 2 == 0 && _netCursor + 1 < n) { _netCursor++; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.UpPressed && _netCursor >= 2) { _netCursor -= 2; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.DownPressed && _netCursor + 2 < n) { _netCursor += 2; ctx.Audio.PlaySfx(SfxId.UiHover); }

        if (Raylib.IsKeyPressed(KeyboardKey.Q)) { _netDelay = Math.Max(0, _netDelay - 1); ctx.Audio.PlaySfx(SfxId.UiHover, 0.9f); }
        if (Raylib.IsKeyPressed(KeyboardKey.E)) { _netDelay = Math.Min(4, _netDelay + 1); ctx.Audio.PlaySfx(SfxId.UiHover, 1.15f); }
        if (Raylib.IsKeyPressed(KeyboardKey.M)) { _netForceLoopback = !_netForceLoopback; ctx.Audio.PlaySfx(SfxId.UiHover, 1.1f); }

        if (inp.MouseLeftPressed)
        {
            for (int i = 0; i < n; i++)
            {
                if (Raylib.CheckCollisionPointRec(inp.MousePos, GetNetArenaCardRect(i)))
                {
                    if (_netCursor == i)
                    {
                        launchGameId = FeaturedNetplayGameIds[i];
                        inputDelayFrames = _netDelay;
                        forceLoopback = _netForceLoopback;
                        return true;
                    }
                    _netCursor = i;
                    ctx.Audio.PlaySfx(SfxId.UiHover);
                    return false;
                }
            }
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(40, 588, 352, 54)))
            {
                _netDelay = (_netDelay + 1) % 5;
                ctx.Audio.PlaySfx(SfxId.UiHover, 1.1f);
                return false;
            }
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(408, 588, 352, 54)))
            {
                _netForceLoopback = !_netForceLoopback;
                ctx.Audio.PlaySfx(SfxId.UiHover, 1.1f);
                return false;
            }
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(810, 594, 412, 52)))
            {
                launchGameId = FeaturedNetplayGameIds[_netCursor];
                inputDelayFrames = _netDelay;
                forceLoopback = _netForceLoopback;
                return true;
            }
        }

        if (inp.ConfirmPressed)
        {
            launchGameId = FeaturedNetplayGameIds[_netCursor];
            inputDelayFrames = _netDelay;
            forceLoopback = _netForceLoopback;
            return true;
        }
        return false;
    }

    public void RenderNetplayLobby(GameContext ctx, IReadOnlyList<GameDescriptor> catalog, RenderTexture2D preview3D, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.PhosphorMint);
        DrawScreenHeader(assets, Localization.T("net.title"), Palette.PhosphorMint);

        // Top GGPO Rollback Protocol Telemetry Bar
        Rectangle bar = new(40, 82, 1200, 56);
        DrawHelpers.DrawPanel(bar, Palette.CabinetIndigo, Palette.PhosphorMint, 0.14f, 1.5f);
        Raylib.DrawTextEx(assets.BodyBoldFont, Localization.T("net.subtitle"), new Vector2(58, 92), 16, 0.35f, Palette.WarmIvory);
        Raylib.DrawTextEx(assets.MonoFont, "12-BYTE QUANTIZED PACKET · 128-FRAME RING BUFFER · PREDICTION + MISPREDICTION REPLAY · ORLEANS + SIGNALR",
            new Vector2(58, 115), 12.2f, 0.4f, Palette.PhosphorMint);

        bool liveAvail = ctx.LiveService?.IsSignalRConnected == true && !_netForceLoopback;
        DrawHelpers.DrawBadge(new Vector2(1015, 98), liveAvail ? "SIGNALR LIVE READY" : "LOOPBACK SIM READY",
            assets.MonoFont, liveAvail ? Palette.PhosphorMint : Palette.MarqueeAmber, Palette.CabinetVoid, 12.5f);

        // Left Section: 6 Featured 2P Rollback Arenas (2x3 grid)
        Raylib.DrawTextEx(assets.DisplayFont, Localization.T("net.arenas"), new Vector2(42, 152), 24, 1.1f, Palette.WarmIvory);

        GameDescriptor? selDesc = null;
        for (int i = 0; i < FeaturedNetplayGameIds.Length; i++)
        {
            var g = catalog.FirstOrDefault(x => x.Id == FeaturedNetplayGameIds[i]);
            if (g is null) continue;
            bool foc = i == _netCursor;
            if (foc) selDesc = g;
            Rectangle r = GetNetArenaCardRect(i);

            DrawHelpers.DrawPanel(r, foc ? Palette.PanelElevated : Palette.CabinetIndigo,
                foc ? Palette.PhosphorMint : Palette.HairlineBorder, 0.1f, foc ? 2.2f : 1.1f);

            // Left art thumbnail strip
            Rectangle thumb = new(r.X + 8, r.Y + 8, 96, r.Height - 16);
            if (assets.TryGetTexture(g.ArtTextureKey, out Texture2D art))
                DrawHelpers.DrawCoverTexture(art, thumb, Color.White);
            else
                Raylib.DrawRectangleRec(thumb, Palette.AnodizedSteel);
            Raylib.DrawRectangleRoundedLinesEx(thumb, 0.08f, 4, 1.2f, g.AccentColor);

            Raylib.DrawTextEx(assets.DisplayFont, g.Title.ToUpperInvariant(), new Vector2(r.X + 116, r.Y + 12), 23, 0.8f,
                foc ? Palette.PhosphorMint : Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyFont, g.Subtitle, new Vector2(r.X + 116, r.Y + 42), 14, 0.3f, Palette.MutedSlate);
            DrawHelpers.DrawBadge(new Vector2(r.X + 116, r.Y + 78), g.Is3D ? "3D ROLLBACK 2P" : "HD 2D ROLLBACK 2P",
                assets.MonoFont, Palette.WithAlpha(g.AccentColor, 46), g.AccentColor, 11.5f);
        }

        // Bottom-Left Settings Pills: Input Delay & Transport Mode
        Rectangle delayR = new(40, 588, 352, 54);
        DrawHelpers.DrawPanel(delayR, Palette.AnodizedSteel, Palette.MarqueeAmber, 0.18f, 1.3f);
        Raylib.DrawTextEx(assets.MonoFont, $"{Localization.T("net.delay")} [Q/E]", new Vector2(delayR.X + 14, delayR.Y + 8), 11.5f, 0.4f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.DisplayFont, $"<  {_netDelay} FRAMES ({_netDelay * 8.3f:0.#} ms)  >", new Vector2(delayR.X + 14, delayR.Y + 24), 22, 0.8f, Palette.MarqueeAmber);

        Rectangle modeR = new(408, 588, 352, 54);
        DrawHelpers.DrawPanel(modeR, Palette.AnodizedSteel, Palette.ElectricCobalt, 0.18f, 1.3f);
        Raylib.DrawTextEx(assets.MonoFont, $"{Localization.T("net.mode")} [M]", new Vector2(modeR.X + 14, modeR.Y + 8), 11.5f, 0.4f, Palette.MutedSlate);
        string modeVal = _netForceLoopback ? Localization.T("net.mode_sim") : Localization.T("net.mode_live");
        Raylib.DrawTextEx(assets.DisplayFont, modeVal, new Vector2(modeR.X + 14, modeR.Y + 24), 22, 0.8f, Palette.ElectricCobalt);

        // Right Column: Live Blender 3D Model Bay + Protocol Spec + Launch CTA
        Rectangle right = new(792, 152, 448, 506);
        DrawHelpers.DrawPanel(right, Palette.CabinetIndigo, Palette.PhosphorMint, 0.05f, 1.7f);

        Rectangle vp = new(808, 168, 416, 256);
        Raylib.DrawTexturePro(preview3D.Texture, new Rectangle(0, 0, preview3D.Texture.Width, -preview3D.Texture.Height), vp, Vector2.Zero, 0f, Color.White);
        Raylib.DrawRectangleRoundedLinesEx(vp, 0.04f, 6, 1.6f, Palette.PhosphorMint);
        DrawHelpers.DrawBadge(new Vector2(820, 178),
            selDesc?.ModelKey == "cyber_samurai" ? "BLENDER 3D · CYBER SAMURAI" : "BLENDER 3D LIVE ARENA",
            assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 220), Palette.PhosphorMint, 12f);

        if (selDesc is not null)
        {
            Raylib.DrawTextEx(assets.DisplayFont, selDesc.Title.ToUpperInvariant(), new Vector2(812, 438), 32, 1.1f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyBoldFont, selDesc.Subtitle, new Vector2(812, 474), 15.5f, 0.4f, selDesc.AccentColor);
            Raylib.DrawTextEx(assets.MonoFont, $"MAX ROLLBACK: 10 FRAMES · TICK: 120Hz · PING SYNC: AUTO", new Vector2(812, 508), 12f, 0.35f, Palette.MutedSlate);
            Raylib.DrawTextEx(assets.MonoFont, $"ROOM PROTOCOL: ORLEANS MATCHMAKING + SIGNALR HUB", new Vector2(812, 528), 12f, 0.35f, Palette.ElectricCobalt);
            Raylib.DrawTextEx(assets.MonoFont, $"CONTROLS: P1 WASD+J/K/L  vs  REMOTE P2 (GGPO SYNC)", new Vector2(812, 548), 12f, 0.35f, Palette.MarqueeAmber);
        }

        DrawHelpers.DrawArcadeButton(new Rectangle(810, 594, 412, 52), Localization.T("net.launch"), assets.DisplayFont, true, Palette.PhosphorMint, appTime);
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("net.footer"), 640, 682, 13.5f, 0.5f, Palette.MutedSlate);
    }

    private static Rectangle GetNetArenaCardRect(int idx)
    {
        int col = idx % 2;
        int row = idx / 2;
        return new Rectangle(40 + col * 368, 186 + row * 130, 352, 118);
    }

    public bool UpdateSkinsStore(GameContext ctx, GameSettings s, out string? toastMsg)
    {
        toastMsg = null;
        var inp = ctx.Input;
        int n = CabinetSkins.All.Count;
        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp)) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
        if (inp.P1.UpPressed) { _skinCursor = (_skinCursor + n - 1) % n; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.DownPressed) { _skinCursor = (_skinCursor + 1) % n; ctx.Audio.PlaySfx(SfxId.UiHover); }

        if (inp.MouseLeftPressed)
        {
            for (int i = 0; i < n; i++)
            {
                if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(48, 102 + i * 94, 710, 84)))
                {
                    if (_skinCursor == i)
                    {
                        var sk = CabinetSkins.All[i];
                        bool ok = ctx.Profile.TryUnlockOrEquipSkin(sk, s);
                        ctx.Audio.PlaySfx(ok ? SfxId.PowerUp : SfxId.UiBack);
                        toastMsg = ok ? $"{Localization.Pick(sk.NameEn, sk.NameId)} {Localization.T("skins.equipped")}!" : Localization.T("skins.need_tokens");
                        return false;
                    }
                    _skinCursor = i;
                    ctx.Audio.PlaySfx(SfxId.UiHover);
                    return false;
                }
            }
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(810, 600, 412, 54)))
            {
                var sk = CabinetSkins.All[_skinCursor];
                bool ok = ctx.Profile.TryUnlockOrEquipSkin(sk, s);
                ctx.Audio.PlaySfx(ok ? SfxId.PowerUp : SfxId.UiBack);
                toastMsg = ok ? $"{Localization.Pick(sk.NameEn, sk.NameId)} {Localization.T("skins.equipped")}!" : Localization.T("skins.need_tokens");
                return false;
            }
        }

        if (inp.ConfirmPressed)
        {
            var sk = CabinetSkins.All[_skinCursor];
            bool ok = ctx.Profile.TryUnlockOrEquipSkin(sk, s);
            ctx.Audio.PlaySfx(ok ? SfxId.PowerUp : SfxId.UiBack);
            toastMsg = ok ? $"{Localization.Pick(sk.NameEn, sk.NameId)} {Localization.T("skins.equipped")}!" : Localization.T("skins.need_tokens");
        }
        return false;
    }

    public void RenderSkinsStore(GameContext ctx, GameSettings s, RenderTexture2D cabPreview3D, float appTime)
    {
        var assets = ctx.Assets;
        var sel = CabinetSkins.All[_skinCursor];
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, sel.PrimaryAccent);
        DrawScreenHeader(assets, Localization.T("skins.title"), sel.PrimaryAccent);

        for (int i = 0; i < CabinetSkins.All.Count; i++)
        {
            var sk = CabinetSkins.All[i];
            Rectangle r = new(48, 102 + i * 94, 710, 84);
            bool foc = i == _skinCursor;
            bool owned = ctx.Profile.Data.UnlockedSkins.Contains(sk.Id);
            bool active = s.ActiveSkinId.Equals(sk.Id, StringComparison.OrdinalIgnoreCase);

            DrawHelpers.DrawPanel(r, foc ? Palette.PanelElevated : Palette.CabinetIndigo, foc ? sk.PrimaryAccent : Palette.HairlineBorder, 0.1f, foc ? 2.2f : 1.1f);
            // Dual color swatch chip
            Raylib.DrawCircle((int)r.X + 34, (int)r.Y + 42, 18, sk.PrimaryAccent);
            Raylib.DrawCircle((int)r.X + 54, (int)r.Y + 42, 14, sk.SecondaryAccent);

            Raylib.DrawTextEx(assets.DisplayFont, Localization.Pick(sk.NameEn, sk.NameId).ToUpperInvariant(), new Vector2(r.X + 86, r.Y + 12), 26, 1f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyFont, Localization.Pick(sk.DescEn, sk.DescId), new Vector2(r.X + 86, r.Y + 44), 14.5f, 0.3f, Palette.MutedSlate);

            string badge = active ? Localization.T("skins.equipped") : (owned ? "OWNED" : $"{sk.CostTokens} TOKENS");
            Color bg = active ? Palette.PhosphorMint : (owned ? Palette.AnodizedSteel : sk.PrimaryAccent);
            Color fg = active || !owned ? Palette.CabinetVoid : Palette.WarmIvory;
            DrawHelpers.DrawBadge(new Vector2(r.X + r.Width - 128, r.Y + 28), badge, assets.MonoFont, bg, fg, 12.5f);
        }

        // Right 3D Tinted Cabinet Preview
        Rectangle right = new(788, 102, 452, 568);
        DrawHelpers.DrawPanel(right, Palette.CabinetIndigo, sel.PrimaryAccent, 0.05f, 1.8f);
        Rectangle vp = new(804, 118, 420, 290);
        Raylib.DrawTexturePro(cabPreview3D.Texture, new Rectangle(0, 0, cabPreview3D.Texture.Width, -cabPreview3D.Texture.Height), vp, Vector2.Zero, 0f, sel.CabinetTint);
        Raylib.DrawRectangleRoundedLinesEx(vp, 0.04f, 6, 1.6f, sel.PrimaryAccent);

        DrawHelpers.DrawBadge(new Vector2(816, 128), $"{Localization.T("hub.coins")}: {ctx.Profile.Data.Tokens}", assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 220), Palette.MarqueeAmber, 13f);
        Raylib.DrawTextEx(assets.DisplayFont, Localization.Pick(sel.NameEn, sel.NameId).ToUpperInvariant(), new Vector2(810, 424), 34, 1.2f, sel.PrimaryAccent);
        Raylib.DrawTextEx(assets.BodyFont, Localization.Pick(sel.DescEn, sel.DescId), new Vector2(810, 466), 15.5f, 0.3f, Palette.WarmIvory);

        bool selOwned = ctx.Profile.Data.UnlockedSkins.Contains(sel.Id);
        bool selActive = s.ActiveSkinId.Equals(sel.Id, StringComparison.OrdinalIgnoreCase);
        string btnTxt = selActive ? Localization.T("skins.equipped") : (selOwned ? Localization.T("skins.owned") : $"{Localization.T("skins.buy")} ({sel.CostTokens})");
        DrawHelpers.DrawArcadeButton(new Rectangle(810, 600, 412, 54), btnTxt, assets.DisplayFont, true, selActive ? Palette.PhosphorMint : sel.PrimaryAccent, appTime);
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.back"), 400, 686, 14, 0.6f, Palette.MutedSlate);
    }

    public bool UpdateLeaderboards(GameContext ctx)
    {
        var inp = ctx.Input;
        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp)) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
        if (inp.P1.LeftPressed || inp.TabPrevPressed) { _lbScopeIdx = (_lbScopeIdx + 3) % 4; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.RightPressed || inp.TabNextPressed) { _lbScopeIdx = (_lbScopeIdx + 1) % 4; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.MouseLeftPressed)
        {
            for (int i = 0; i < 4; i++)
            {
                if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(110 + i * 268, 86, 256, 38)))
                { _lbScopeIdx = i; ctx.Audio.PlaySfx(SfxId.UiHover); }
            }
        }
        return false;
    }

    public bool UpdateOptions(GameContext ctx, GameSettings s, AudioSynthEngine audio, out bool saved)
    {
        saved = false;
        var inp = ctx.Input;

        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp))
        {
            s.Save();
            audio.ApplyVolumes(s);
            audio.PlaySfx(SfxId.UiBack);
            saved = true;
            return true;
        }

        if (inp.P1.UpPressed) { _optCursor = (_optCursor + OptRows - 1) % OptRows; audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.DownPressed) { _optCursor = (_optCursor + 1) % OptRows; audio.PlaySfx(SfxId.UiHover); }

        for (int i = 0; i < OptRows; i++)
        {
            if (Raylib.CheckCollisionPointRec(inp.MousePos, GetOptionRowRect(i)))
            {
                _optCursor = i;
                if (inp.MouseLeftPressed)
                {
                    if (i == OptRows - 1)
                    {
                        s.Save(); audio.ApplyVolumes(s); audio.PlaySfx(SfxId.UiConfirm);
                        saved = true; return true;
                    }
                    AdjustOption(s, audio, i, +1);
                    return false;
                }
            }
        }

        if (inp.P1.LeftPressed) AdjustOption(s, audio, _optCursor, -1);
        if (inp.P1.RightPressed) AdjustOption(s, audio, _optCursor, +1);
        if (inp.ConfirmPressed)
        {
            if (_optCursor == OptRows - 1)
            {
                s.Save(); audio.ApplyVolumes(s); audio.PlaySfx(SfxId.UiConfirm);
                saved = true; return true;
            }
            AdjustOption(s, audio, _optCursor, +1);
        }
        return false;
    }

    private static void AdjustOption(GameSettings s, AudioSynthEngine audio, int row, int dir)
    {
        switch (row)
        {
            case 0: s.InputDevice = s.InputDevice == InputDevicePreference.KeyboardMouse ? InputDevicePreference.Gamepad : InputDevicePreference.KeyboardMouse; break;
            case 1: s.KeyboardLayout = s.KeyboardLayout == KeyboardPreset.WasdDefault ? KeyboardPreset.ArrowsClassic : KeyboardPreset.WasdDefault; break;
            case 2: s.Language = s.Language == AppLanguage.English ? AppLanguage.Indonesian : AppLanguage.English; Localization.Current = s.Language; break;
            case 3: s.ShaderPack = (ShaderPackId)(((int)s.ShaderPack + 5 + dir) % 5); break;
            case 4: s.UiProfile = (PlatformUiProfile)(((int)s.UiProfile + 3 + dir) % 3); break;
            case 5: s.EnableOnlineSync = !s.EnableOnlineSync; break;
            case 6: s.EnableBloom = !s.EnableBloom; break;
            case 7: s.MasterVolume = Math.Clamp(MathF.Round((s.MasterVolume + dir * 0.1f) * 10f) / 10f, 0f, 1f); audio.ApplyVolumes(s); break;
            case 8: s.MusicVolume = Math.Clamp(MathF.Round((s.MusicVolume + dir * 0.1f) * 10f) / 10f, 0f, 1f); audio.ApplyVolumes(s); break;
            case 9: s.SfxVolume = Math.Clamp(MathF.Round((s.SfxVolume + dir * 0.1f) * 10f) / 10f, 0f, 1f); audio.ApplyVolumes(s); break;
            case 10: s.TargetFps = s.TargetFps switch { 60 => 120, 120 => 144, _ => 60 }; Raylib.SetTargetFPS(s.TargetFps); break;
            case 11: s.EnableCrtOverlay = !s.EnableCrtOverlay; break;
            case 12: s.ScreenShakeScale = s.ScreenShakeScale switch { < 0.1f => 0.5f, < 0.8f => 1.0f, _ => 0.0f }; break;
            case 13: s.Fullscreen = !s.Fullscreen; Raylib.ToggleFullscreen(); break;
        }
        audio.PlaySfx(SfxId.UiHover, dir > 0 ? 1.15f : 0.9f);
    }

    public void RenderOptions(GameContext ctx, GameSettings s, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.MarqueeAmber);
        DrawScreenHeader(assets, Localization.T("opt.title"), Palette.MarqueeAmber);

        Rectangle padBar = new(70, 88, 1140, 38);
        bool hasPad = ctx.Input.AnyGamepadAvailable;
        DrawHelpers.DrawPanel(padBar, Palette.AnodizedSteel, hasPad ? Palette.PhosphorMint : Palette.HairlineBorder, 0.2f, 1.2f);
        string padMsg = hasPad
            ? $"{Localization.T("opt.gamepad_status")}: {Localization.T("opt.gamepad_connected")} ({ctx.Input.ActiveGamepadName})"
            : $"{Localization.T("opt.gamepad_status")}: {Localization.T("opt.gamepad_none")}";
        Raylib.DrawTextEx(assets.MonoFont, padMsg, new Vector2(92, 98), 14.5f, 0.4f, hasPad ? Palette.PhosphorMint : Palette.MutedSlate);

        string shaderName = s.ShaderPack switch
        {
            ShaderPackId.ArcadeCrt => "Arcade CRT Phosphor",
            ShaderPackId.NeonSynthwave => "Neon Synthwave",
            ShaderPackId.EmeraldMatrix => "Emerald Matrix",
            ShaderPackId.PocketAmber => "Pocket Amber CRT",
            _ => "Candy HDR Bloom"
        };
        string uiProf = s.UiProfile switch
        {
            PlatformUiProfile.HandheldBigPicture => "Handheld Big-Picture",
            PlatformUiProfile.TouchOverlay => "Touch / Mobile Overlay",
            _ => "Desktop 16:9"
        };

        (string Label, string Value, Color Col)[] rows =
        {
            (Localization.T("opt.input_device"), s.InputDevice == InputDevicePreference.Gamepad ? "Gamepad" : "KB & Mouse (Default)", Palette.MarqueeAmber),
            (Localization.T("opt.key_preset"), s.KeyboardLayout == KeyboardPreset.ArrowsClassic ? "Arrows + ZXCV" : "WASD + JKL/Mouse", Palette.WarmIvory),
            (Localization.T("opt.language"), s.Language == AppLanguage.Indonesian ? "Bahasa Indonesia" : "English", Palette.PhosphorMint),
            (Localization.T("opt.shader_pack"), shaderName, Palette.RoyalViolet),
            (Localization.T("opt.ui_profile"), uiProf, Palette.ElectricCobalt),
            (Localization.T("opt.online_sync"), s.EnableOnlineSync ? Localization.T("opt.on") : Localization.T("opt.off"), s.EnableOnlineSync ? Palette.PhosphorMint : Palette.MutedSlate),
            (Localization.T("opt.bloom"), s.EnableBloom ? Localization.T("opt.on") : Localization.T("opt.off"), s.EnableBloom ? Palette.PhosphorMint : Palette.MutedSlate),
            (Localization.T("opt.master_vol"), $"{(int)(s.MasterVolume * 100)}%", Palette.ElectricCobalt),
            (Localization.T("opt.music_vol"), $"{(int)(s.MusicVolume * 100)}%", Palette.ElectricCobalt),
            (Localization.T("opt.sfx_vol"), $"{(int)(s.SfxVolume * 100)}%", Palette.ElectricCobalt),
            (Localization.T("opt.target_fps"), $"{s.TargetFps} FPS", Palette.PhosphorMint),
            (Localization.T("opt.crt"), s.EnableCrtOverlay ? Localization.T("opt.on") : Localization.T("opt.off"), s.EnableCrtOverlay ? Palette.MarqueeAmber : Palette.MutedSlate),
            (Localization.T("opt.shake"), $"{(int)(s.ScreenShakeScale * 100)}%", Palette.WarmIvory),
            (Localization.T("opt.fullscreen"), s.Fullscreen ? Localization.T("opt.on") : Localization.T("opt.off"), Palette.WarmIvory)
        };

        for (int i = 0; i < rows.Length; i++)
        {
            Rectangle r = GetOptionRowRect(i);
            bool foc = i == _optCursor;
            DrawHelpers.DrawPanel(r, foc ? Palette.PanelElevated : Palette.CabinetIndigo, foc ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.14f, foc ? 2f : 1f);
            Raylib.DrawTextEx(assets.BodyBoldFont, rows[i].Label, new Vector2(r.X + 16, r.Y + 18), 16, 0.3f, Palette.WarmIvory);

            string v = $"< {rows[i].Value} >";
            Vector2 vsz = Raylib.MeasureTextEx(assets.MonoFont, v, 14.5f, 0.4f);
            Raylib.DrawTextEx(assets.MonoFont, v, new Vector2(r.X + r.Width - vsz.X - 16, r.Y + 19), 14.5f, 0.4f, rows[i].Col);
        }

        DrawHelpers.DrawArcadeButton(GetOptionRowRect(OptRows - 1), Localization.T("opt.save"), assets.DisplayFont, _optCursor == OptRows - 1, Palette.PhosphorMint, appTime);
    }

    public bool UpdateTournaments(GameContext ctx, TournamentManager tm, out string? launchFeaturedGameId)
    {
        launchFeaturedGameId = null;
        var inp = ctx.Input;
        int n = tm.Events.Count;

        if (inp.BackPressed || inp.MouseRightPressed || IsBackTapped(inp)) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
        if (inp.P1.UpPressed) { _tourCursor = (_tourCursor + n - 1) % n; ctx.Audio.PlaySfx(SfxId.UiHover); }
        if (inp.P1.DownPressed) { _tourCursor = (_tourCursor + 1) % n; ctx.Audio.PlaySfx(SfxId.UiHover); }

        if (Raylib.IsKeyPressed(KeyboardKey.M) && ctx.LiveService is not null)
        {
            _ = ctx.LiveService.RequestMatchmakingAsync(tm.Events[_tourCursor].FeaturedGameId, ctx.Settings.PlayerName);
            ctx.Audio.PlaySfx(SfxId.PowerUp);
        }

        if (inp.MouseLeftPressed)
        {
            for (int i = 0; i < n; i++)
            {
                if (Raylib.CheckCollisionPointRec(inp.MousePos, GetTourCardRect(i)))
                {
                    if (_tourCursor == i) { launchFeaturedGameId = tm.Events[i].FeaturedGameId; return true; }
                    _tourCursor = i;
                    ctx.Audio.PlaySfx(SfxId.UiHover);
                    return false;
                }
            }
            if (Raylib.CheckCollisionPointRec(inp.MousePos, new Rectangle(820, 608, 420, 52)))
            {
                launchFeaturedGameId = tm.Events[_tourCursor].FeaturedGameId;
                return true;
            }
        }

        if (inp.ConfirmPressed)
        {
            launchFeaturedGameId = tm.Events[_tourCursor].FeaturedGameId;
            return true;
        }
        return false;
    }

    public void RenderTournaments(GameContext ctx, TournamentManager tm, IReadOnlyList<GameDescriptor> catalog, RenderTexture2D trophy3D, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.MarqueeAmber);
        DrawScreenHeader(assets, Localization.T("tour.title"), Palette.MarqueeAmber);

        // Season 01 Hero Banner Left
        Rectangle hero = new(40, 86, 730, 128);
        DrawHelpers.DrawPanel(hero, Palette.CabinetIndigo, Palette.MarqueeAmber, 0.06f, 1.6f);
        if (assets.TryGetTexture("cat_tournaments", out Texture2D tex))
        {
            DrawHelpers.DrawCoverTexture(tex, new Rectangle(hero.X + 2, hero.Y + 2, hero.Width - 4, hero.Height - 4), Palette.WithAlpha(Color.White, 140));
            Raylib.DrawRectangleGradientH((int)hero.X + 2, (int)hero.Y + 2, (int)hero.Width - 4, (int)hero.Height - 4,
                Palette.WithAlpha(Palette.CabinetVoid, 238), Palette.WithAlpha(Palette.CabinetVoid, 60));
        }
        Raylib.DrawTextEx(assets.DisplayFont, Localization.T("tour.season"), new Vector2(62, 102), 30, 1.4f, Palette.MarqueeAmber);
        Raylib.DrawTextEx(assets.BodyFont, Localization.Pick("Compete in Weekly Cups, Monthly Championships & Community Events for bonus Tokens!",
            "Ikuti Piala Mingguan, Kejuaraan Bulanan & Acara Komunitas untuk meraih Koin hadiah!"),
            new Vector2(62, 140), 15.5f, 0.3f, Palette.WarmIvory);

        string lobbyTxt = ctx.LiveService?.ActiveTicket is { } tk
            ? $"LOBBY {tk.RoomCode} · {tk.PlayersInRoom} PLAYERS ({tk.Status})"
            : $"{Localization.T("tour.matchmaking")}: [M] FIND MATCH";
        DrawHelpers.DrawBadge(new Vector2(62, 174), lobbyTxt, assets.MonoFont, Palette.WithAlpha(Palette.PhosphorMint, 42), Palette.PhosphorMint, 12.5f);

        // 4 Selectable Tournament Cards
        for (int i = 0; i < tm.Events.Count; i++)
        {
            var ev = tm.Events[i];
            Rectangle cr = GetTourCardRect(i);
            bool foc = i == _tourCursor;
            DrawHelpers.DrawPanel(cr, foc ? Palette.PanelElevated : Palette.CabinetIndigo, foc ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.1f, foc ? 2.2f : 1.2f);
            DrawHelpers.DrawBadge(new Vector2(cr.X + 16, cr.Y + 12), Localization.Pick(ev.CadenceEn, ev.CadenceId),
                assets.MonoFont, Palette.WithAlpha(Palette.MarqueeAmber, 38), Palette.MarqueeAmber, 11.5f);
            Raylib.DrawTextEx(assets.DisplayFont, Localization.Pick(ev.TitleEn, ev.TitleId).ToUpperInvariant(), new Vector2(cr.X + 16, cr.Y + 40), 26, 0.9f, Palette.WarmIvory);
            string gTitle = catalog.FirstOrDefault(g => g.Id == ev.FeaturedGameId)?.Title ?? ev.FeaturedGameId;
            Raylib.DrawTextEx(assets.BodyFont, $"Featured: {gTitle}  ·  Target: {ev.TargetScore:N0}", new Vector2(cr.X + 16, cr.Y + 72), 14.5f, 0.3f, Palette.ElectricCobalt);
            DrawHelpers.DrawBadge(new Vector2(cr.X + cr.Width - 146, cr.Y + 34), $"+{ev.PrizeTokens:N0} TOKENS", assets.MonoFont, Palette.MarqueeAmber, Palette.CabinetVoid, 13f);
        }

        // Right Panel: Live Blender 3D Golden Trophy Cup + Bracket Standings
        Rectangle right = new(796, 86, 444, 588);
        DrawHelpers.DrawPanel(right, Palette.CabinetIndigo, Palette.HairlineBorder, 0.05f, 1.6f);

        Rectangle vp = new(812, 100, 412, 232);
        Raylib.DrawTexturePro(trophy3D.Texture, new Rectangle(0, 0, trophy3D.Texture.Width, -trophy3D.Texture.Height), vp, Vector2.Zero, 0f, Color.White);
        Raylib.DrawRectangleRoundedLinesEx(vp, 0.04f, 6, 1.5f, Palette.MarqueeAmber);
        DrawHelpers.DrawBadge(new Vector2(824, 110), "BLENDER 3D CHAMPIONSHIP CUP", assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 210), Palette.MarqueeAmber, 11.5f);

        var activeEv = tm.Events[_tourCursor];
        Raylib.DrawTextEx(assets.DisplayFont, Localization.Pick("LIVE STANDINGS", "KLASEMEN LANGSUNG"), new Vector2(816, 348), 26, 1.2f, Palette.WarmIvory);
        for (int s = 0; s < Math.Min(5, activeEv.Standings.Count); s++)
        {
            var st = activeEv.Standings[s];
            float y = 386 + s * 40f;
            Raylib.DrawRectangle(814, (int)y, 408, 34, Palette.WithAlpha(Palette.AnodizedSteel, (s & 1) == 0 ? (byte)165 : (byte)95));
            Raylib.DrawTextEx(assets.MonoFont, $"#{s + 1}", new Vector2(826, y + 8), 16, 0.6f, s == 0 ? Palette.MarqueeAmber : Palette.MutedSlate);
            Raylib.DrawTextEx(assets.BodyBoldFont, $"{st.PlayerName} [{st.Region}]", new Vector2(870, y + 8), 16, 0.4f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.MonoFont, st.Score.ToString("N0"), new Vector2(1115, y + 8), 16, 0.6f, Palette.PhosphorMint);
        }

        DrawHelpers.DrawArcadeButton(new Rectangle(820, 608, 400, 52), Localization.T("tour.enter"), assets.DisplayFont, true, Palette.MarqueeAmber, appTime);
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.back"), 405, 688, 14, 0.6f, Palette.MutedSlate);
    }

    public void RenderLeaderboards(GameContext ctx, IReadOnlyList<GameDescriptor> catalog, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.ElectricCobalt);
        DrawScreenHeader(assets, Localization.T("lb.title"), Palette.ElectricCobalt);

        // Scope Filter Bar: Global · Country [ID] · Friends · Seasonal S01
        string[] scopes = { "GLOBAL", "COUNTRY [ID]", "FRIENDS", "SEASONAL S01" };
        for (int s = 0; s < 4; s++)
        {
            Rectangle sr = new(110 + s * 268, 86, 256, 38);
            bool act = s == _lbScopeIdx;
            DrawHelpers.DrawPanel(sr, act ? Palette.PanelElevated : Palette.AnodizedSteel, act ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.2f, act ? 2f : 1.1f);
            DrawHelpers.DrawCenteredText(assets.DisplayFont, scopes[s], sr.X + sr.Width * 0.5f, sr.Y + 7, 21, 1f, act ? Palette.MarqueeAmber : Palette.MutedSlate);
        }

        Rectangle tour = new(110, 134, 1060, 48);
        DrawHelpers.DrawPanel(tour, Palette.AnodizedSteel, Palette.ElectricCobalt, 0.14f, 1.4f);
        string syncInfo = ctx.LiveService?.IsOnline == true
            ? $"LIVE SERVICES CONNECTED (EF Core + Redis + Orleans + SignalR) · {ctx.LiveService.LastRealtimeFeed}"
            : "OFFLINE-FIRST HALL OF FAME · Ready for live EF Core + SignalR sync when GameMachine.Services runs";
        Raylib.DrawTextEx(assets.BodyFont, syncInfo, new Vector2(130, 148), 15, 0.3f, Palette.WarmIvory);

        Rectangle table = new(110, 192, 1060, 470);
        DrawHelpers.DrawPanel(table, Palette.CabinetIndigo, Palette.HairlineBorder, 0.04f, 1.4f);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("lb.rank"), new Vector2(140, 206), 14, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("lb.player"), new Vector2(240, 206), 14, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("lb.game"), new Vector2(490, 206), 14, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("lb.score"), new Vector2(880, 206), 14, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("lb.grade"), new Vector2(1070, 206), 14, 0.8f, Palette.MutedSlate);
        Raylib.DrawLineEx(new Vector2(126, 232), new Vector2(1154, 232), 1.2f, Palette.HairlineBorder);

        var entries = _lbScopeIdx switch
        {
            1 => ctx.Profile.Data.Leaderboards.Where(e => e.Region.Equals("ID", StringComparison.OrdinalIgnoreCase)).ToList(),
            2 => ctx.Profile.Data.Leaderboards.Where(e => e.PlayerName is "ARIANA" or "MISCHA" or "FADHILA" or "SYUBADUBIN").ToList(),
            _ => ctx.Profile.Data.Leaderboards
        };
        int show = Math.Min(10, entries.Count);
        for (int i = 0; i < show; i++)
        {
            var e = entries[i];
            float y = 242 + i * 40f;
            if ((i & 1) == 0) Raylib.DrawRectangle(122, (int)y - 4, 1036, 36, Palette.WithAlpha(Palette.AnodizedSteel, 115));
            Color rankCol = i == 0 ? Palette.MarqueeAmber : (i == 1 ? Palette.WarmIvory : (i == 2 ? Palette.SunsetCoral : Palette.MutedSlate));
            string gameTitle = catalog.FirstOrDefault(g => g.Id == e.GameId)?.Title ?? e.GameId;

            Raylib.DrawTextEx(assets.MonoFont, $"#{i + 1:D2}", new Vector2(140, y + 4), 18, 0.6f, rankCol);
            Raylib.DrawTextEx(assets.BodyBoldFont, $"{e.PlayerName} [{e.Region}]", new Vector2(240, y + 4), 17, 0.4f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyFont, gameTitle, new Vector2(490, y + 4), 17, 0.4f, Palette.ElectricCobalt);
            Raylib.DrawTextEx(assets.MonoFont, e.Score.ToString("N0"), new Vector2(880, y + 4), 18, 0.6f, Palette.PhosphorMint);
            Raylib.DrawTextEx(assets.DisplayFont, e.Grade, new Vector2(1082, y + 1), 24, 1f, e.Grade == "S" ? Palette.MarqueeAmber : Palette.WarmIvory);
        }

        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.back"), 640, 682, 15, 0.8f, Palette.MutedSlate);
    }

    public void RenderAchievements(GameContext ctx, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.PhosphorMint);
        DrawScreenHeader(assets, Localization.T("ach.title"), Palette.PhosphorMint);

        var missions = ctx.Profile.GetDailyMissions();
        for (int i = 0; i < missions.Count; i++)
        {
            var m = missions[i];
            Rectangle mr = new(70 + i * 386, 94, 368, 92);
            DrawHelpers.DrawPanel(mr, Palette.AnodizedSteel, m.Completed ? Palette.PhosphorMint : Palette.MarqueeAmber, 0.12f, 1.6f);
            Raylib.DrawTextEx(assets.BodyBoldFont, Localization.Pick(m.TitleEn, m.TitleId), new Vector2(mr.X + 16, mr.Y + 12), 16, 0.4f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.MonoFont, $"+{m.RewardTokens} {Localization.T("hub.coins")}", new Vector2(mr.X + 16, mr.Y + 36), 13, 0.5f, Palette.MarqueeAmber);
            DrawHelpers.DrawProgressBar(new Rectangle(mr.X + 16, mr.Y + 62, 260, 14), m.Progress / (float)Math.Max(1, m.Target), Palette.PhosphorMint, Palette.CabinetVoid, Palette.HairlineBorder);
            Raylib.DrawTextEx(assets.MonoFont, $"{m.Progress}/{m.Target}", new Vector2(mr.X + 286, mr.Y + 61), 13, 0.5f, Palette.WarmIvory);
        }

        var achs = ctx.Profile.Achievements;
        for (int i = 0; i < achs.Count; i++)
        {
            var a = achs[i];
            int col = i % 2;
            int row = i / 2;
            Rectangle ar = new(70 + col * 580, 206 + row * 90, 560, 78);
            DrawHelpers.DrawPanel(ar, a.Unlocked ? Palette.PanelElevated : Palette.CabinetIndigo,
                a.Unlocked ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.12f, a.Unlocked ? 2f : 1.1f);

            Raylib.DrawCircle((int)ar.X + 36, (int)ar.Y + 39, 20, a.Unlocked ? Palette.MarqueeAmber : Palette.AnodizedSteel);
            DrawHelpers.DrawCenteredText(assets.DisplayFont, a.Unlocked ? "★" : "—", ar.X + 36, ar.Y + 24, 28, 1f, a.Unlocked ? Palette.CabinetVoid : Palette.MutedSlate);

            Raylib.DrawTextEx(assets.DisplayFont, Localization.Pick(a.TitleEn, a.TitleId).ToUpperInvariant(), new Vector2(ar.X + 70, ar.Y + 12), 24, 0.8f,
                a.Unlocked ? Palette.MarqueeAmber : Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyFont, Localization.Pick(a.DescEn, a.DescId), new Vector2(ar.X + 70, ar.Y + 42), 14.5f, 0.3f, Palette.MutedSlate);
            DrawHelpers.DrawBadge(new Vector2(ar.X + ar.Width - 108, ar.Y + 24),
                a.Unlocked ? Localization.T("ach.unlocked") : $"+{a.RewardTokens}",
                assets.MonoFont, a.Unlocked ? Palette.PhosphorMint : Palette.AnodizedSteel,
                a.Unlocked ? Palette.CabinetVoid : Palette.MarqueeAmber, 12f);
        }

        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.back"), 640, 682, 15, 0.8f, Palette.MutedSlate);
    }

    public void RenderCredits(GameContext ctx, RenderTexture2D emblem3D, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.MarqueeAmber);
        DrawScreenHeader(assets, Localization.T("cred.title"), Palette.MarqueeAmber);

        // ============================================================
        // LEFT PANEL — ABOUT GAME MACHINE & LIVE 3D GOLDEN COIN EMBLEM
        // ============================================================
        Rectangle aboutCard = new(36, 84, 434, 574);
        DrawHelpers.DrawPanel(aboutCard, Palette.CabinetIndigo, Palette.MarqueeAmber, 0.05f, 1.8f);

        // Live 3D Syubadubin Golden Coin Emblem Viewport
        Rectangle vp = new(50, 98, 406, 206);
        Raylib.DrawTexturePro(emblem3D.Texture, new Rectangle(0, 0, emblem3D.Texture.Width, -emblem3D.Texture.Height), vp, Vector2.Zero, 0f, Color.White);
        Raylib.DrawRectangleRoundedLinesEx(vp, 0.04f, 6, 1.6f, Palette.MarqueeAmber);
        DrawHelpers.DrawBadge(new Vector2(60, 108), "BLENDER 3D · GOLDEN COIN", assets.MonoFont,
            Palette.WithAlpha(Palette.CabinetVoid, 215), Palette.MarqueeAmber, 11.5f);
        DrawHelpers.DrawBadge(new Vector2(364, 108), "v2.2.0", assets.MonoFont,
            Palette.PhosphorMint, Palette.CabinetVoid, 12f);

        // Creator Spotlight Card
        Rectangle creatorBox = new(50, 316, 406, 84);
        DrawHelpers.DrawPanel(creatorBox, Palette.AnodizedSteel, Palette.PhosphorMint, 0.12f, 1.6f);
        DrawHelpers.DrawCenteredText(assets.DisplayFont, "ARIANA MISCHA FADHILA", 253, 325, 29, 1.4f, Palette.PhosphorMint);
        DrawHelpers.DrawCenteredText(assets.BodyBoldFont, "SYUBADUBIN STUDIOS", 253, 357, 15.5f, 1.4f, Palette.MarqueeAmber);
        DrawHelpers.DrawCenteredText(assets.BodyFont, Localization.T("app.credit.full"), 253, 378, 12.2f, 0.25f, Palette.MutedSlate);

        // Concise About Description
        DrawWrappedAboutText(assets.BodyFont, Localization.T("cred.about_desc"), new Rectangle(52, 412, 402, 58), 13.8f, Palette.WarmIvory);

        // 2x2 Spec Tiles
        DrawAboutSpecTile(assets, new Rectangle(50, 480, 198, 76), "LIBRARY", "105 GAMES", "100 Built-in + 5 Mods", Palette.MarqueeAmber);
        DrawAboutSpecTile(assets, new Rectangle(258, 480, 198, 76), "3D & 2D ASSETS", "12 3D · 27 2D", "HD Sprites + Art", Palette.ElectricCobalt);
        DrawAboutSpecTile(assets, new Rectangle(50, 566, 198, 76), "MULTIPLAYER", "GGPO 120Hz", "Rollback + SignalR", Palette.PhosphorMint);
        DrawAboutSpecTile(assets, new Rectangle(258, 566, 198, 76), "ARCHITECTURE", ".NET 10", "Raylib-cs · Orleans", Palette.SunsetCoral);

        // ============================================================
        // RIGHT PANEL — CINEMATIC STARFIELD & SCROLLING CREDITS REEL
        // ============================================================
        Rectangle cinema = new(488, 84, 756, 574);
        DrawHelpers.DrawPanel(cinema, Palette.CabinetVoid, Palette.HairlineBorder, 0.04f, 1.7f);

        int scX = 496, scY = 92, scW = 740, scH = 558;
        Raylib.BeginScissorMode(scX, scY, scW, scH);

        // Deep space animated starfield + subtle synthwave glow horizon
        Raylib.DrawRectangleGradientV(scX, scY, scW, scH, Palette.CabinetVoid, Palette.WithAlpha(Palette.CabinetIndigo, 215));
        for (int s = 0; s < CreditStars.Length; s++)
        {
            var st = CreditStars[s];
            float sx = scX + st.X * scW;
            float sy = scY + ((st.Y * scH - appTime * st.Speed) % scH + scH) % scH;
            byte alpha = (byte)(100 + 110 * (0.5f + 0.5f * MathF.Sin(appTime * 3.1f + s)));
            Color sc = (s % 5 == 0) ? Palette.MarqueeAmber : ((s % 7 == 0) ? Palette.PhosphorMint : Palette.WarmIvory);
            Raylib.DrawCircleV(new Vector2(sx, sy), st.Size, Palette.WithAlpha(sc, alpha));
        }

        // Subtle glowing arcade horizon rings at bottom of cinema
        Raylib.DrawLineEx(new Vector2(scX, scY + scH - 42), new Vector2(scX + scW, scY + scH - 42), 1f, Palette.WithAlpha(Palette.MarqueeAmber, 38));
        Raylib.DrawLineEx(new Vector2(scX, scY + scH - 22), new Vector2(scX + scW, scY + scH - 22), 1f, Palette.WithAlpha(Palette.PhosphorMint, 32));

        // Render Scrolling Credits Script
        float centerX = scX + scW * 0.5f;
        float cursorY = scY + scH - 18f - _creditsScrollY;

        for (int i = 0; i < CreditScript.Length; i++)
        {
            var line = CreditScript[i];
            float lh = GetCreditLineHeight(line.Kind);
            if (cursorY + lh >= scY - 24f && cursorY <= scY + scH + 24f)
            {
                string txt = Localization.Pick(line.En, line.Id);
                switch (line.Kind)
                {
                    case CreditLineKind.Title:
                        DrawHelpers.DrawCenteredText(assets.DisplayFont, txt, centerX, cursorY + 4f, 46f, 2.4f, Palette.MarqueeAmber);
                        break;

                    case CreditLineKind.Section:
                        DrawHelpers.DrawCenteredText(assets.DisplayFont, txt, centerX, cursorY + 10f, 26f, 1.8f, Palette.PhosphorMint);
                        Raylib.DrawLineEx(new Vector2(centerX - 130f, cursorY + 38f), new Vector2(centerX + 130f, cursorY + 38f), 1.4f, Palette.WithAlpha(Palette.PhosphorMint, 120));
                        break;

                    case CreditLineKind.Spotlight:
                        float pulse = 0.65f + 0.35f * MathF.Sin(appTime * 4.5f);
                        Rectangle spBox = new(centerX - 245f, cursorY + 8f, 490f, 60f);
                        DrawHelpers.DrawPanel(spBox, Palette.WithAlpha(Palette.PanelElevated, 220),
                            Palette.Lerp(Palette.MarqueeAmber, Palette.PhosphorMint, pulse), 0.16f, 2.2f);
                        DrawHelpers.DrawCenteredText(assets.DisplayFont, $"*  {txt}  *", centerX, cursorY + 20f, 36f, 2f, Palette.MarqueeAmber);
                        break;

                    case CreditLineKind.Role:
                        DrawHelpers.DrawCenteredText(assets.MonoFont, txt, centerX, cursorY + 6f, 13.5f, 0.9f, Palette.ElectricCobalt);
                        break;

                    case CreditLineKind.Name:
                        DrawHelpers.DrawCenteredText(assets.BodyBoldFont, txt, centerX, cursorY + 4f, 19f, 0.5f, Palette.WarmIvory);
                        break;

                    case CreditLineKind.Detail:
                        DrawHelpers.DrawCenteredText(assets.BodyFont, txt, centerX, cursorY + 4f, 14.5f, 0.35f, Palette.MutedSlate);
                        break;

                    case CreditLineKind.Divider:
                        Raylib.DrawLineEx(new Vector2(centerX - 180f, cursorY + 15f), new Vector2(centerX - 16f, cursorY + 15f), 1f, Palette.HairlineBorder);
                        Raylib.DrawCircle((int)centerX, (int)(cursorY + 15f), 3.5f, Palette.MarqueeAmber);
                        Raylib.DrawLineEx(new Vector2(centerX + 16f, cursorY + 15f), new Vector2(centerX + 180f, cursorY + 15f), 1f, Palette.HairlineBorder);
                        break;

                    case CreditLineKind.Finale:
                        Color finCol = Palette.Lerp(Palette.MarqueeAmber, Palette.PhosphorMint, 0.5f + 0.5f * MathF.Sin(appTime * 5f));
                        DrawHelpers.DrawCenteredText(assets.DisplayFont, txt, centerX, cursorY + 8f, 40f, 2.2f, finCol);
                        break;
                }
            }
            cursorY += lh;
        }

        // Top & bottom cinema vignette masks for smooth fade-in / fade-out
        Raylib.DrawRectangleGradientV(scX, scY, scW, 56, Palette.CabinetVoid, Palette.WithAlpha(Palette.CabinetVoid, 0));
        Raylib.DrawRectangleGradientV(scX, scY + scH - 56, scW, 56, Palette.WithAlpha(Palette.CabinetVoid, 0), Palette.CabinetVoid);

        Raylib.EndScissorMode();

        // Top Cinema Overlay Badges + Right Progress Bar
        DrawHelpers.DrawBadge(new Vector2(506, 98), "CINEMATIC CREDITS REEL", assets.MonoFont,
            Palette.WithAlpha(Palette.CabinetIndigo, 225), Palette.MarqueeAmber, 11.5f);

        string speedTag = _creditsSpeedMult < 0f ? "<< REWIND 2.6x"
                        : _creditsSpeedMult > 1.5f ? ">> FAST 3.2x"
                        : _creditsPaused ? "|| PAUSED"
                        : "> AUTO 1.0x";
        Color speedCol = _creditsPaused ? Palette.CandyRed : (_creditsSpeedMult > 1.5f ? Palette.MarqueeAmber : Palette.PhosphorMint);
        DrawHelpers.DrawBadge(new Vector2(1086, 98), speedTag, assets.MonoFont,
            Palette.WithAlpha(Palette.CabinetIndigo, 230), speedCol, 11.5f);

        float totalMax = ComputeCreditsTotalHeight() + 560f;
        float progress = Math.Clamp(_creditsScrollY / MathF.Max(1f, totalMax), 0f, 1f);
        Raylib.DrawRectangleRounded(new Rectangle(1231, 134, 5, 504), 0.5f, 4, Palette.AnodizedSteel);
        Raylib.DrawRectangleRounded(new Rectangle(1231, 134 + progress * 452f, 5, 52), 0.5f, 4, Palette.MarqueeAmber);

        // Bottom Controls Bar
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.footer"), 640, 678, 13.5f, 0.5f, Palette.WarmIvory);
    }

    private static void DrawAboutSpecTile(AssetManager assets, Rectangle r, string k, string val, string sub, Color col)
    {
        DrawHelpers.DrawPanel(r, Palette.AnodizedSteel, Palette.HairlineBorder, 0.14f, 1.1f);
        Raylib.DrawTextEx(assets.MonoFont, k, new Vector2(r.X + 12, r.Y + 9), 11f, 0.5f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.DisplayFont, val, new Vector2(r.X + 12, r.Y + 25), 25f, 0.8f, col);
        Raylib.DrawTextEx(assets.BodyFont, sub, new Vector2(r.X + 12, r.Y + 53), 12.2f, 0.25f, Palette.WarmIvory);
    }

    private static void DrawWrappedAboutText(Font font, string text, Rectangle bounds, float size, Color color)
    {
        float y = bounds.Y;
        string[] words = text.Split(' ');
        string line = string.Empty;
        for (int i = 0; i < words.Length; i++)
        {
            string probe = line.Length == 0 ? words[i] : $"{line} {words[i]}";
            if (Raylib.MeasureTextEx(font, probe, size, 0.35f).X > bounds.Width && line.Length > 0)
            {
                Raylib.DrawTextEx(font, line, new Vector2(bounds.X, y), size, 0.35f, color);
                y += size + 4f;
                if (y + size > bounds.Y + bounds.Height + 6f) return;
                line = words[i];
            }
            else line = probe;
        }
        if (line.Length > 0)
            Raylib.DrawTextEx(font, line, new Vector2(bounds.X, y), size, 0.35f, color);
    }

    private static void DrawScreenHeader(AssetManager assets, string title, Color accent)
    {
        Raylib.DrawRectangle(0, 0, GameContext.Width, 68, Palette.WithAlpha(Palette.CabinetIndigo, 245));
        Raylib.DrawLineEx(new Vector2(0, 68), new Vector2(GameContext.Width, 68), 2f, accent);
        DrawHelpers.DrawPanel(BackButtonRect, Palette.AnodizedSteel, Palette.WithAlpha(accent, 195), 0.25f, 1.4f);
        DrawHelpers.DrawCenteredText(assets.MonoFont, "< BACK", BackButtonRect.X + BackButtonRect.Width * 0.5f, BackButtonRect.Y + 10, 14f, 0.6f, Palette.WarmIvory);
        DrawHelpers.DrawCenteredText(assets.DisplayFont, title, 640, 14, 42, 2f, accent);
    }

    private static Rectangle GetOptionRowRect(int idx)
    {
        if (idx == OptRows - 1) return new Rectangle(450, 644, 380, 52);
        int col = idx / 7;
        int row = idx % 7;
        return new Rectangle(70 + col * 580, 140 + row * 68, 560, 56);
    }

    private static Rectangle GetTourCardRect(int idx) => new(40, 228 + idx * 112, 730, 102);
}
