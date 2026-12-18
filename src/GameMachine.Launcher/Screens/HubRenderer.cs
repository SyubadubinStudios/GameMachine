using System.Diagnostics;
using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Launcher.Screens;

public enum HubActionType
{
    None,
    LaunchGame,
    StartPartyMode,
    OpenNetplay,
    OpenSkinsStore,
    OpenOptions,
    OpenLeaderboards,
    OpenTournaments,
    OpenAchievements,
    OpenCredits,
    ToggleLanguage,
    ExitApp
}

public readonly record struct HubAction(HubActionType Type, GameDescriptor? SelectedGame = null, bool TwoPlayer = false);

/// <summary>
/// Midnight Candy Cabinet &amp; Illuminated Marquee Hub UI supporting ALL 100 playable arcade legends + Mods,
/// Page Jump browsing, Handheld Big-Picture Mode (Steam Deck / ROG Ally / Legion Go), and Live 3D Cabinet Bay.
/// </summary>
public sealed class HubRenderer
{
    private static readonly GameCategory?[] CategoryTabs =
    {
        null, GameCategory.Classic, GameCategory.BeatEmUp, GameCategory.Fighting,
        GameCategory.RunAndGun, GameCategory.Racing, GameCategory.LightGun, GameCategory.Mods
    };

    private int _categoryIdx;
    private int _selectedIdx;
    private int _scrollRow;
    private bool _twoPlayerToggle;
    private bool _searchActive;
    private string _searchQuery = string.Empty;
    private readonly List<GameDescriptor> _filtered = new(110);
    private float _turntableAngle;

    private static int GetColumns(GameSettings s) => s.UiProfile == PlatformUiProfile.HandheldBigPicture ? 2 : 3;
    private static int GetVisibleRows(GameSettings s) => s.UiProfile == PlatformUiProfile.HandheldBigPicture ? 2 : 3;

    public void SelectCategory(IReadOnlyList<GameDescriptor> all, GameCategory? category, GameSettings settings)
    {
        _categoryIdx = Array.IndexOf(CategoryTabs, category);
        if (_categoryIdx < 0) _categoryIdx = 0;
        _selectedIdx = 0;
        _scrollRow = 0;
        RebuildFilter(all, settings);
    }

    public void SelectById(IReadOnlyList<GameDescriptor> all, string id, GameSettings settings)
    {
        _categoryIdx = 0;
        RebuildFilter(all, settings);
        for (int i = 0; i < _filtered.Count; i++)
        {
            if (_filtered[i].Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            {
                _selectedIdx = i;
                EnsureVisible(settings);
                return;
            }
        }
    }

    private void RebuildFilter(IReadOnlyList<GameDescriptor> all, GameSettings settings, HashSet<string>? favorites = null)
    {
        _filtered.Clear();
        GameCategory? target = CategoryTabs[_categoryIdx];
        string q = _searchQuery.Trim();
        for (int i = 0; i < all.Count; i++)
        {
            var g = all[i];
            if (target.HasValue && g.Category != target.Value) continue;
            if (!string.IsNullOrEmpty(q))
            {
                bool match = g.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                          || g.SubtitleEn.Contains(q, StringComparison.OrdinalIgnoreCase)
                          || g.SubtitleId.Contains(q, StringComparison.OrdinalIgnoreCase)
                          || (q.Equals("3d", StringComparison.OrdinalIgnoreCase) && g.Is3D)
                          || (q.Equals("2p", StringComparison.OrdinalIgnoreCase) && g.SupportsTwoPlayer)
                          || (q.Equals("fav", StringComparison.OrdinalIgnoreCase) && favorites is not null && favorites.Contains(g.Id));
                if (!match) continue;
            }
            _filtered.Add(g);
        }
        if (_selectedIdx >= _filtered.Count) _selectedIdx = Math.Max(0, _filtered.Count - 1);
        EnsureVisible(settings);
    }

    private void EnsureVisible(GameSettings settings)
    {
        int cols = GetColumns(settings);
        int visRows = GetVisibleRows(settings);
        int row = _selectedIdx / cols;
        if (row < _scrollRow) _scrollRow = row;
        if (row >= _scrollRow + visRows) _scrollRow = row - visRows + 1;
        _scrollRow = Math.Max(0, _scrollRow);
    }

    public HubAction Update(GameContext ctx, IReadOnlyList<GameDescriptor> all, float dt, float appTime)
    {
        if (_filtered.Count == 0) RebuildFilter(all, ctx.Settings);
        _turntableAngle += dt * 36f;

        var inp = ctx.Input;
        int cols = GetColumns(ctx.Settings);
        int visRows = GetVisibleRows(ctx.Settings);
        int perPage = cols * visRows;

        // Live Search Input Mode ('/' to search 100+ games instantaneously)
        if (Raylib.IsKeyPressed(KeyboardKey.Slash))
        {
            _searchActive = !_searchActive;
            ctx.Audio.PlaySfx(SfxId.UiHover, 1.2f);
            return default;
        }
        if (_searchActive)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.Enter))
            {
                _searchActive = false;
                return default;
            }
            if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && _searchQuery.Length > 0)
            {
                _searchQuery = _searchQuery[..^1];
                _selectedIdx = 0;
                RebuildFilter(all, ctx.Settings, ctx.Profile.Data.FavoriteGames);
            }
            int ch;
            while ((ch = Raylib.GetCharPressed()) > 0)
            {
                if (ch >= 32 && ch <= 125 && ch != '/' && _searchQuery.Length < 18)
                {
                    _searchQuery += (char)ch;
                    _selectedIdx = 0;
                    RebuildFilter(all, ctx.Settings, ctx.Profile.Data.FavoriteGames);
                }
            }
            return default;
        }

        // Global quick hotkeys
        if (Raylib.IsKeyPressed(KeyboardKey.O)) return new HubAction(HubActionType.OpenOptions);
        if (Raylib.IsKeyPressed(KeyboardKey.L)) return new HubAction(HubActionType.OpenLeaderboards);
        if (Raylib.IsKeyPressed(KeyboardKey.E)) return new HubAction(HubActionType.OpenTournaments);
        if (Raylib.IsKeyPressed(KeyboardKey.T)) return new HubAction(HubActionType.OpenAchievements);
        if (Raylib.IsKeyPressed(KeyboardKey.C)) return new HubAction(HubActionType.OpenCredits);
        if (Raylib.IsKeyPressed(KeyboardKey.N)) return new HubAction(HubActionType.OpenNetplay);
        if (Raylib.IsKeyPressed(KeyboardKey.S) && !Raylib.IsKeyDown(KeyboardKey.LeftControl) && inp.P1.DownPressed == false) { }
        if (Raylib.IsKeyPressed(KeyboardKey.F3)) return new HubAction(HubActionType.OpenSkinsStore);
        if (Raylib.IsKeyPressed(KeyboardKey.P)) return new HubAction(HubActionType.StartPartyMode, null, _twoPlayerToggle);
        if (Raylib.IsKeyPressed(KeyboardKey.F) && _filtered.Count > 0)
        {
            ctx.Profile.ToggleFavorite(_filtered[_selectedIdx].Id);
            ctx.Audio.PlaySfx(SfxId.Pickup, 1.3f);
            return default;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.F2)) return new HubAction(HubActionType.ToggleLanguage);

        if (inp.TabNextPressed)
        {
            _categoryIdx = (_categoryIdx + 1) % CategoryTabs.Length;
            _selectedIdx = 0;
            RebuildFilter(all, ctx.Settings);
            ctx.Audio.PlaySfx(SfxId.UiHover, 1.15f);
        }
        else if (inp.TabPrevPressed)
        {
            _categoryIdx = (_categoryIdx + CategoryTabs.Length - 1) % CategoryTabs.Length;
            _selectedIdx = 0;
            RebuildFilter(all, ctx.Settings);
            ctx.Audio.PlaySfx(SfxId.UiHover, 0.9f);
        }

        // Fast Page Jump for 100+ Games (PgUp / PgDn)
        int prev = _selectedIdx;
        if (Raylib.IsKeyPressed(KeyboardKey.PageDown)) _selectedIdx = Math.Min(_filtered.Count - 1, _selectedIdx + perPage);
        if (Raylib.IsKeyPressed(KeyboardKey.PageUp))   _selectedIdx = Math.Max(0, _selectedIdx - perPage);

        if (inp.P1.RightPressed && _selectedIdx + 1 < _filtered.Count) _selectedIdx++;
        if (inp.P1.LeftPressed && _selectedIdx - 1 >= 0) _selectedIdx--;
        if (inp.P1.DownPressed && _selectedIdx + cols < _filtered.Count) _selectedIdx += cols;
        if (inp.P1.UpPressed && _selectedIdx - cols >= 0) _selectedIdx -= cols;
        if (inp.MouseWheel != 0f)
        {
            int maxScroll = Math.Max(0, (_filtered.Count - 1) / cols - visRows + 1);
            _scrollRow = Math.Clamp(_scrollRow - Math.Sign(inp.MouseWheel), 0, maxScroll);
        }

        if (prev != _selectedIdx)
        {
            EnsureVisible(ctx.Settings);
            ctx.Audio.PlaySfx(SfxId.UiHover);
            _twoPlayerToggle = false;
        }

        GameDescriptor? sel = _filtered.Count > 0 ? _filtered[_selectedIdx] : null;
        Vector2 m = inp.MousePos;

        if (inp.MouseLeftPressed)
        {
            for (int c = 0; c < CategoryTabs.Length; c++)
            {
                if (Raylib.CheckCollisionPointRec(m, GetCategoryTabRect(c)))
                {
                    _categoryIdx = c;
                    _selectedIdx = 0;
                    RebuildFilter(all, ctx.Settings);
                    ctx.Audio.PlaySfx(SfxId.UiHover, 1.1f);
                    return default;
                }
            }

            if (Raylib.CheckCollisionPointRec(m, GetLangButtonRect())) return new HubAction(HubActionType.ToggleLanguage);
            if (Raylib.CheckCollisionPointRec(m, GetTopToolRect(0))) return new HubAction(HubActionType.OpenOptions);
            if (Raylib.CheckCollisionPointRec(m, GetTopToolRect(1))) return new HubAction(HubActionType.OpenLeaderboards);
            if (Raylib.CheckCollisionPointRec(m, GetTopToolRect(2))) return new HubAction(HubActionType.OpenTournaments);
            if (Raylib.CheckCollisionPointRec(m, GetTopToolRect(3))) return new HubAction(HubActionType.OpenSkinsStore);
            if (Raylib.CheckCollisionPointRec(m, GetTopToolRect(4))) return new HubAction(HubActionType.OpenCredits);

            // Search pill, Party Mode pill, Rollback Netplay pill & Touch Page Jump buttons inside hero banner
            if (Raylib.CheckCollisionPointRec(m, new Rectangle(355, 142, 188, 26))) { _searchActive = !_searchActive; return default; }
            if (Raylib.CheckCollisionPointRec(m, new Rectangle(550, 142, 32, 26)))
            {
                _selectedIdx = Math.Max(0, _selectedIdx - perPage);
                EnsureVisible(ctx.Settings);
                ctx.Audio.PlaySfx(SfxId.UiHover, 0.9f);
                return default;
            }
            if (Raylib.CheckCollisionPointRec(m, new Rectangle(738, 142, 32, 26)))
            {
                _selectedIdx = Math.Min(Math.Max(0, _filtered.Count - 1), _selectedIdx + perPage);
                EnsureVisible(ctx.Settings);
                ctx.Audio.PlaySfx(SfxId.UiHover, 1.15f);
                return default;
            }
            if (Raylib.CheckCollisionPointRec(m, new Rectangle(465, 84, 140, 26))) return new HubAction(HubActionType.StartPartyMode, null, _twoPlayerToggle);
            if (Raylib.CheckCollisionPointRec(m, new Rectangle(465, 113, 185, 24))) return new HubAction(HubActionType.OpenNetplay);

            int startIdx = _scrollRow * cols;
            for (int slot = 0; slot < perPage; slot++)
            {
                int idx = startIdx + slot;
                if (idx >= _filtered.Count) break;
                if (Raylib.CheckCollisionPointRec(m, GetCardRect(slot, ctx.Settings)))
                {
                    if (_selectedIdx == idx)
                        return new HubAction(HubActionType.LaunchGame, _filtered[idx], _twoPlayerToggle);
                    _selectedIdx = idx;
                    _twoPlayerToggle = false;
                    ctx.Audio.PlaySfx(SfxId.UiHover);
                    return default;
                }
            }

            if (sel is not null)
            {
                if (Raylib.CheckCollisionPointRec(m, GetLaunchButtonRect(sel.SupportsTwoPlayer)))
                    return new HubAction(HubActionType.LaunchGame, sel, _twoPlayerToggle);
                if (sel.SupportsTwoPlayer && Raylib.CheckCollisionPointRec(m, GetTwoPlayerButtonRect()))
                {
                    _twoPlayerToggle = !_twoPlayerToggle;
                    ctx.Audio.PlaySfx(SfxId.UiHover, 1.25f);
                    return default;
                }
            }
        }

        if (inp.ConfirmPressed && sel is not null)
            return new HubAction(HubActionType.LaunchGame, sel, _twoPlayerToggle);

        return default;
    }

    public void Render3DPreviewTexture(GameContext ctx, IReadOnlyList<GameDescriptor> all, RenderTexture2D target, float appTime, string? overrideModel = null, Color? overrideAccent = null)
    {
        if (_filtered.Count == 0) RebuildFilter(all, ctx.Settings);
        GameDescriptor? sel = _filtered.Count > 0 ? _filtered[_selectedIdx] : null;
        Color accent = overrideAccent ?? sel?.AccentColor ?? Palette.MarqueeAmber;
        string modelKey = overrideModel ?? sel?.ModelKey ?? "arcade_cabinet";

        Raylib.BeginTextureMode(target);
        Raylib.ClearBackground(Palette.CabinetIndigo);
        Raylib.DrawRectangleGradientV(0, 0, target.Texture.Width, target.Texture.Height,
            Palette.CabinetIndigo, Palette.WithAlpha(accent, 48));

        bool isVehicle = modelKey is "supercar_retro" or "gt_racer" or "rally_4x4" or "starfighter_3d" or "boss_dreadnought" or "mecha_rex";
        bool isSamurai = modelKey == "cyber_samurai";
        bool isCoin = modelKey == "arcade_coin_emblem";
        var cam = new Camera3D
        {
            Position = modelKey == "arcade_cabinet" ? new Vector3(0f, 1.55f, 3.25f)
                     : isVehicle ? new Vector3(0f, 2.40f, 5.55f)
                     : isSamurai ? new Vector3(0f, 1.85f, 4.25f)
                     : isCoin ? new Vector3(0f, 1.15f, 3.15f)
                     : new Vector3(0f, 1.65f, 3.55f),
            Target = modelKey == "arcade_cabinet" ? new Vector3(0f, 0.95f, 0f)
                   : isVehicle ? new Vector3(0f, 0.65f, 0f)
                   : isSamurai ? new Vector3(0f, 1.10f, 0f)
                   : isCoin ? new Vector3(0f, 1.02f, 0f)
                   : new Vector3(0f, 0.95f, 0f),
            Up = Vector3.UnitY,
            FovY = 38f,
            Projection = CameraProjection.Perspective
        };

        Raylib.BeginMode3D(cam);

        float pedR = isVehicle ? 2.65f : 1.15f;
        Raylib.DrawCylinder(new Vector3(0, -0.14f, 0), pedR, pedR * 1.08f, 0.14f, 32, Palette.AnodizedSteel);
        Raylib.DrawCircle3D(new Vector3(0, 0.02f, 0), pedR * 0.98f, Vector3.UnitX, 90f, accent);
        Raylib.DrawCircle3D(new Vector3(0, 0.02f, 0), pedR * 0.72f, Vector3.UnitX, 90f, Palette.WithAlpha(Palette.WarmIvory, 90));

        float floatY = MathF.Sin(appTime * 2.2f) * 0.04f;
        if (ctx.Assets.TryGetModel(modelKey, out Model mdl))
        {
            float sc = isVehicle ? 0.88f : 1.0f;
            Raylib.DrawModelEx(mdl, new Vector3(0, floatY, 0), Vector3.UnitY, (appTime * 36f) % 360f, Vector3.One * sc, Color.White);
        }
        else
        {
            Raylib.DrawCube(new Vector3(0, 0.9f + floatY, 0), 0.9f, 1.7f, 0.8f, accent);
        }

        Raylib.EndMode3D();
        Raylib.EndTextureMode();
    }

    public void Render(GameContext ctx, IReadOnlyList<GameDescriptor> all, RenderTexture2D preview3D, float appTime)
    {
        if (_filtered.Count == 0 && string.IsNullOrEmpty(_searchQuery)) RebuildFilter(all, ctx.Settings, ctx.Profile.Data.FavoriteGames);
        var assets = ctx.Assets;
        var skin = CabinetSkins.GetById(ctx.Settings.ActiveSkinId);
        GameDescriptor? sel = _filtered.Count > 0 ? _filtered[_selectedIdx] : null;
        Color accent = sel?.AccentColor ?? skin.PrimaryAccent;
        int cols = GetColumns(ctx.Settings);
        int visRows = GetVisibleRows(ctx.Settings);
        int perPage = cols * visRows;

        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, skin.GridTint);

        // ============================================================
        // TOP MARQUEE RAIL (0..58)
        // ============================================================
        Raylib.DrawRectangle(0, 0, GameContext.Width, 58, Palette.WithAlpha(Palette.CabinetIndigo, 245));
        Raylib.DrawLineEx(new Vector2(0, 58), new Vector2(GameContext.Width, 58), 1.5f, Palette.HairlineBorder);

        Raylib.DrawRectangleRounded(new Rectangle(14, 10, 8, 38), 0.4f, 4, Palette.MarqueeAmber);
        Raylib.DrawTextEx(assets.DisplayFont, "GAME MACHINE", new Vector2(28, 8), 26, 1.2f, Palette.WarmIvory);
        Raylib.DrawTextEx(assets.MonoFont, "SYUBADUBIN STUDIOS", new Vector2(29, 36), 10.5f, 1.0f, Palette.MarqueeAmber);

        for (int c = 0; c < CategoryTabs.Length; c++)
        {
            Rectangle tr = GetCategoryTabRect(c);
            bool active = c == _categoryIdx;
            string label = CategoryTabs[c].HasValue ? Localization.T(CategoryTabs[c]!.Value.ToLocKey()) : Localization.T("cat.all");
            if (active)
            {
                Raylib.DrawRectangleRounded(tr, 0.25f, 6, Palette.WithAlpha(Palette.MarqueeAmber, 34));
                Raylib.DrawLineEx(new Vector2(tr.X + 4, tr.Y + tr.Height - 2), new Vector2(tr.X + tr.Width - 4, tr.Y + tr.Height - 2), 2.5f, Palette.MarqueeAmber);
            }
            DrawHelpers.DrawCenteredText(assets.DisplayFont, label, tr.X + tr.Width * 0.5f, tr.Y + 9, 16.5f, 0.5f,
                active ? Palette.MarqueeAmber : Palette.MutedSlate);
        }

        Rectangle langR = GetLangButtonRect();
        DrawHelpers.DrawPanel(langR, Palette.PanelElevated, Palette.PhosphorMint, 0.28f, 1.3f);
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.Current == AppLanguage.Indonesian ? "ID" : "EN",
            langR.X + langR.Width * 0.5f, langR.Y + 8, 14, 0.5f, Palette.PhosphorMint);

        string[] toolLabels = { "OPT", "TOP", "EVT", "SKIN", "ABOUT" };
        for (int t = 0; t < toolLabels.Length; t++)
        {
            Rectangle r = GetTopToolRect(t);
            bool hov = Raylib.CheckCollisionPointRec(ctx.Input.MousePos, r);
            DrawHelpers.DrawPanel(r, hov ? Palette.PanelElevated : Palette.AnodizedSteel, hov ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.25f, 1.2f);
            DrawHelpers.DrawCenteredText(assets.MonoFont, toolLabels[t], r.X + r.Width * 0.5f, r.Y + 9, 12, 0.4f, hov ? Palette.MarqueeAmber : Palette.WarmIvory);
        }

        // ============================================================
        // LEFT HERO + 100-GAME CABINET SHELF
        // ============================================================
        Rectangle heroR = new(20, 72, 760, 108);
        DrawHelpers.DrawPanel(heroR, Palette.CabinetIndigo, Palette.HairlineBorder, 0.08f, 1.4f);
        if (assets.TryGetTexture("hub_hero", out Texture2D heroTex))
        {
            DrawHelpers.DrawCoverTexture(heroTex, new Rectangle(heroR.X + 2, heroR.Y + 2, heroR.Width - 4, heroR.Height - 4), Palette.WithAlpha(Color.White, 115));
            Raylib.DrawRectangleGradientH((int)heroR.X + 2, (int)heroR.Y + 2, (int)heroR.Width - 4, (int)heroR.Height - 4,
                Palette.WithAlpha(Palette.CabinetVoid, 235), Palette.WithAlpha(Palette.CabinetVoid, 65));
        }
        Raylib.DrawTextEx(assets.DisplayFont, Localization.T("app.subtitle"), new Vector2(38, 84), 29, 1.4f, Palette.WarmIvory);
        Raylib.DrawTextEx(assets.BodyFont, Localization.T("app.tagline"), new Vector2(38, 118), 16, 0.4f, Palette.MarqueeAmber);
        DrawHelpers.DrawBadge(new Vector2(38, 144), Localization.T("hub.catalog_count"), assets.MonoFont,
            Palette.WithAlpha(Palette.PhosphorMint, 40), Palette.PhosphorMint, 12f);

        int page = (_selectedIdx / perPage) + 1;
        int totalPages = Math.Max(1, (_filtered.Count + perPage - 1) / perPage);
        // Party Mode CTA pill, Rollback Netplay CTA pill & Tokens badge
        DrawHelpers.DrawBadge(new Vector2(465, 84), "[P] PARTY GAUNTLET", assets.MonoFont, Palette.CandyRed, Palette.WarmIvory, 12f);
        DrawHelpers.DrawBadge(new Vector2(616, 84), $"{Localization.T("hub.coins")}: {ctx.Profile.Data.Tokens}",
            assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 215), skin.PrimaryAccent, 13.5f);
        DrawHelpers.DrawBadge(new Vector2(465, 113), "[N] ROLLBACK NETPLAY", assets.MonoFont,
            Palette.WithAlpha(Palette.PhosphorMint, 48), Palette.PhosphorMint, 11.5f);

        // Live Search pill & Touch Page Jump controls inside Hero bar
        Rectangle searchR = new(355, 142, 188, 26);
        DrawHelpers.DrawPanel(searchR, Palette.WithAlpha(Palette.CabinetVoid, 225), _searchActive ? skin.PrimaryAccent : Palette.HairlineBorder, 0.25f, 1.3f);
        string sText = string.IsNullOrEmpty(_searchQuery)
            ? (_searchActive ? "Type to filter..." : "[/] Search 100+...")
            : $"/ {_searchQuery}";
        Raylib.DrawTextEx(assets.MonoFont, sText, new Vector2(searchR.X + 8, searchR.Y + 6), 12f, 0.4f, _searchActive ? skin.PrimaryAccent : Palette.MutedSlate);

        Rectangle prevPgR = new(550, 142, 32, 26);
        Rectangle nextPgR = new(738, 142, 32, 26);
        DrawHelpers.DrawPanel(prevPgR, Palette.AnodizedSteel, Palette.HairlineBorder, 0.25f, 1.2f);
        DrawHelpers.DrawCenteredText(assets.MonoFont, "<", prevPgR.X + 16, prevPgR.Y + 5, 14f, 0.4f, Palette.MarqueeAmber);
        DrawHelpers.DrawPanel(nextPgR, Palette.AnodizedSteel, Palette.HairlineBorder, 0.25f, 1.2f);
        DrawHelpers.DrawCenteredText(assets.MonoFont, ">", nextPgR.X + 16, nextPgR.Y + 5, 14f, 0.4f, Palette.MarqueeAmber);

        DrawHelpers.DrawBadge(new Vector2(586, 144), $"#{(_filtered.Count > 0 ? _selectedIdx + 1 : 0):D3}/{_filtered.Count:D3} · P{page}/{totalPages}",
            assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 215), Palette.WarmIvory, 11.5f);

        int startIdx = _scrollRow * cols;
        bool bigMode = ctx.Settings.UiProfile == PlatformUiProfile.HandheldBigPicture;

        for (int slot = 0; slot < perPage; slot++)
        {
            int idx = startIdx + slot;
            if (idx >= _filtered.Count) break;
            var g = _filtered[idx];
            bool focused = idx == _selectedIdx;
            Rectangle card = GetCardRect(slot, ctx.Settings);

            if (focused)
            {
                Rectangle glow = new(card.X - 3, card.Y - 3, card.Width + 6, card.Height + 6);
                Raylib.DrawRectangleRounded(glow, 0.11f, 8, Palette.WithAlpha(Palette.MarqueeAmber, 56));
            }

            DrawHelpers.DrawPanel(card, Palette.AnodizedSteel, focused ? Palette.MarqueeAmber : Palette.HairlineBorder, 0.09f, focused ? 2.4f : 1.2f);

            float artH = bigMode ? 140f : 86f;
            Rectangle artRect = new(card.X + 4, card.Y + 4, card.Width - 8, artH);
            if (assets.TryGetTexture(g.ArtTextureKey, out Texture2D art))
                DrawHelpers.DrawCoverTexture(art, artRect, Palette.WithAlpha(Color.White, focused ? (byte)245 : (byte)185));
            else
                Raylib.DrawRectangleRec(artRect, Palette.PanelElevated);

            Raylib.DrawRectangleGradientV((int)artRect.X, (int)(artRect.Y + artH * 0.4f), (int)artRect.Width, (int)(artH * 0.6f),
                Palette.WithAlpha(Palette.CabinetIndigo, 0), Palette.WithAlpha(Palette.CabinetIndigo, 238));

            Raylib.DrawRectangle((int)card.X + 4, (int)card.Y + 4, 5, (int)artH, g.AccentColor);
            if (g.Is3D)
                DrawHelpers.DrawBadge(new Vector2(card.X + card.Width - 46, card.Y + 10), "3D", assets.MonoFont, Palette.MarqueeAmber, Palette.CabinetVoid, 12f);
            if (g.SupportsTwoPlayer)
                DrawHelpers.DrawBadge(new Vector2(card.X + card.Width - (g.Is3D ? 84 : 46), card.Y + 10), "2P", assets.MonoFont, Palette.PhosphorMint, Palette.CabinetVoid, 12f);
            if (g.Category == GameCategory.Mods)
                DrawHelpers.DrawBadge(new Vector2(card.X + 14, card.Y + 10), "MOD", assets.MonoFont, Palette.RoyalViolet, Palette.WarmIvory, 11.5f);
            if (ctx.Profile.Data.FavoriteGames.Contains(g.Id))
                DrawHelpers.DrawBadge(new Vector2(card.X + 14, card.Y + (g.Category == GameCategory.Mods ? 36 : 10)), "FAV", assets.MonoFont, Palette.MarqueeAmber, Palette.CabinetVoid, 11f);

            Raylib.DrawTextEx(assets.DisplayFont, g.Title.ToUpperInvariant(), new Vector2(card.X + 12, card.Y + artH + 8), bigMode ? 28f : 21.5f, 0.8f,
                focused ? Palette.MarqueeAmber : Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyFont, g.Subtitle, new Vector2(card.X + 12, card.Y + artH + (bigMode ? 38f : 32f)), bigMode ? 16f : 13f, 0.3f, Palette.MutedSlate);

            int best = ctx.Profile.GetBestScore(g.Id);
            if (best > 0)
                Raylib.DrawTextEx(assets.MonoFont, $"HI {best:N0}", new Vector2(card.X + card.Width - 88, card.Y + card.Height - 18), 12f, 0.4f, Palette.PhosphorMint);
        }

        int totalRows = (_filtered.Count + cols - 1) / cols;
        if (totalRows > visRows)
        {
            float barH = 472f;
            float thumbH = MathF.Max(26f, barH * (visRows / (float)totalRows));
            float thumbY = 194f + (_scrollRow / (float)(totalRows - visRows)) * (barH - thumbH);
            Raylib.DrawRectangleRounded(new Rectangle(786, 194, 6, barH), 0.5f, 4, Palette.AnodizedSteel);
            Raylib.DrawRectangleRounded(new Rectangle(786, thumbY, 6, thumbH), 0.5f, 4, Palette.MarqueeAmber);
        }

        // ============================================================
        // RIGHT SIGNATURE PANEL — LIVE 3D CABINET INSPECTION BAY
        // ============================================================
        Rectangle bay = new(804, 72, 456, 598);
        DrawHelpers.DrawPanel(bay, Palette.CabinetIndigo, Palette.HairlineBorder, 0.05f, 1.6f);

        Rectangle vpRect = new(818, 86, 428, 266);
        Rectangle vpSrc = new(0, 0, preview3D.Texture.Width, -preview3D.Texture.Height);
        Raylib.DrawTexturePro(preview3D.Texture, vpSrc, vpRect, Vector2.Zero, 0f, Color.White);
        Raylib.DrawRectangleRoundedLinesEx(vpRect, 0.04f, 6, 1.5f, Palette.WithAlpha(accent, 175));
        DrawHelpers.DrawBadge(new Vector2(828, 96), sel?.Is3D == true ? "BLENDER 3D LIVE MODEL" : Localization.T("hub.cabinet_bay"),
            assets.MonoFont, Palette.WithAlpha(Palette.CabinetVoid, 210), accent, 12f);

        if (ctx.LiveService is not null)
        {
            Color netCol = ctx.LiveService.IsOnline ? Palette.PhosphorMint : Palette.MutedSlate;
            DrawHelpers.DrawBadge(new Vector2(1110, 96), ctx.LiveService.StatusSummary, assets.MonoFont,
                Palette.WithAlpha(Palette.CabinetVoid, 210), netCol, 11f);
        }

        if (sel is not null)
        {
            Raylib.DrawTextEx(assets.DisplayFont, sel.Title.ToUpperInvariant(), new Vector2(822, 364), 36, 1.1f, Palette.WarmIvory);
            Raylib.DrawTextEx(assets.BodyBoldFont, sel.Subtitle, new Vector2(822, 404), 16, 0.4f, accent);
            DrawWrappedText(assets.BodyFont, sel.Description, new Rectangle(822, 430, 420, 62), 15f, Palette.MutedSlate);

            Rectangle specR = new(820, 494, 424, 52);
            DrawHelpers.DrawPanel(specR, Palette.AnodizedSteel, Palette.HairlineBorder, 0.14f, 1.1f);
            DrawSpecCol(assets, 834, 501, Localization.T("hub.best_score"), ctx.Profile.GetBestScore(sel.Id).ToString("N0"), Palette.MarqueeAmber);
            DrawSpecCol(assets, 980, 501, Localization.T("hub.players"), sel.SupportsTwoPlayer ? "1P / 2P" : "1P SOLO", Palette.PhosphorMint);
            DrawSpecCol(assets, 1110, 501, Localization.T("hub.mode"), sel.Is3D ? "3D + HDR" : "HD 2D FX", Palette.ElectricCobalt);

            Raylib.DrawTextEx(assets.MonoFont, $"{Localization.T("hub.controls")} ({(ctx.Settings.InputDevice == InputDevicePreference.Gamepad ? "GAMEPAD" : "KB/MOUSE")}):",
                new Vector2(822, 554), 12f, 0.5f, Palette.MutedSlate);
            DrawWrappedText(assets.MonoFont, sel.ControlsHint(ctx.Settings.InputDevice), new Rectangle(822, 571, 422, 34), 12.2f, Palette.WarmIvory);

            DrawHelpers.DrawArcadeButton(GetLaunchButtonRect(sel.SupportsTwoPlayer), $"{Localization.T("hub.play")} [ENTER]", assets.DisplayFont, true, Palette.MarqueeAmber, appTime);
            if (sel.SupportsTwoPlayer)
                DrawHelpers.DrawArcadeButton(GetTwoPlayerButtonRect(), _twoPlayerToggle ? "2P ON" : "1P", assets.DisplayFont, _twoPlayerToggle, Palette.PhosphorMint, appTime);
        }

        // ============================================================
        // BOTTOM TELEMETRY & CREDITS DECK
        // ============================================================
        Raylib.DrawRectangle(0, 684, GameContext.Width, 36, Palette.WithAlpha(Palette.CabinetIndigo, 245));
        Raylib.DrawLineEx(new Vector2(0, 684), new Vector2(GameContext.Width, 684), 1.2f, Palette.HairlineBorder);
        Raylib.DrawTextEx(assets.MonoFont, Localization.T("hub.footer_keys"), new Vector2(14, 695), 11.5f, 0.3f, Palette.MutedSlate);

        long memMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
        string telem = $"{Raylib.GetFPS()} FPS · {memMb} MB | {Localization.T("app.credit.short")}";
        Vector2 tSz = Raylib.MeasureTextEx(assets.MonoFont, telem, 11.5f, 0.3f);
        Raylib.DrawTextEx(assets.MonoFont, telem, new Vector2(GameContext.Width - tSz.X - 14, 695), 11.5f, 0.3f, Palette.PhosphorMint);
    }

    private static void DrawSpecCol(AssetManager assets, float x, float y, string label, string val, Color valCol)
    {
        Raylib.DrawTextEx(assets.MonoFont, label, new Vector2(x, y), 11f, 0.5f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, val, new Vector2(x, y + 16), 18f, 0.6f, valCol);
    }

    private static void DrawWrappedText(Font font, string text, Rectangle bounds, float size, Color color)
    {
        float y = bounds.Y;
        string[] words = text.Split(' ');
        string line = string.Empty;
        for (int i = 0; i < words.Length; i++)
        {
            string probe = line.Length == 0 ? words[i] : $"{line} {words[i]}";
            if (Raylib.MeasureTextEx(font, probe, size, 0.4f).X > bounds.Width && line.Length > 0)
            {
                Raylib.DrawTextEx(font, line, new Vector2(bounds.X, y), size, 0.4f, color);
                y += size + 4f;
                if (y + size > bounds.Y + bounds.Height + 6f) return;
                line = words[i];
            }
            else line = probe;
        }
        if (line.Length > 0)
            Raylib.DrawTextEx(font, line, new Vector2(bounds.X, y), size, 0.4f, color);
    }

    private static Rectangle GetCategoryTabRect(int idx) => new(196 + idx * 91, 12, 87, 34);
    private static Rectangle GetLangButtonRect() => new(942, 12, 38, 34);
    private static Rectangle GetTopToolRect(int idx) => new(988 + idx * 55, 12, 50, 34);
    private static Rectangle GetCardRect(int slot, GameSettings s)
    {
        if (s.UiProfile == PlatformUiProfile.HandheldBigPicture)
        {
            int col = slot % 2;
            int row = slot / 2;
            return new Rectangle(20 + col * 384, 194 + row * 240, 374, 228);
        }
        int c = slot % 3;
        int r = slot / 3;
        return new Rectangle(20 + c * 256, 194 + r * 161, 246, 152);
    }
    private static Rectangle GetLaunchButtonRect(bool has2P) => has2P ? new Rectangle(820, 610, 326, 48) : new Rectangle(820, 610, 424, 48);
    private static Rectangle GetTwoPlayerButtonRect() => new(1156, 610, 88, 48);
}
