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
    private int _lbScopeIdx; // 0=Global, 1=Country (ID), 2=Friends, 3=Seasonal S01
    private const int OptRows = 15; // 14 settings + Save button

    public CabinetSkin SelectedSkin => CabinetSkins.All[_skinCursor];

    public bool UpdateSkinsStore(GameContext ctx, GameSettings s, out string? toastMsg)
    {
        toastMsg = null;
        var inp = ctx.Input;
        int n = CabinetSkins.All.Count;
        if (inp.BackPressed || inp.MouseRightPressed) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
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
        if (inp.BackPressed || inp.MouseRightPressed) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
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

        if (inp.BackPressed || inp.MouseRightPressed)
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

        if (inp.BackPressed || inp.MouseRightPressed) { ctx.Audio.PlaySfx(SfxId.UiBack); return true; }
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

    public void RenderCredits(GameContext ctx, float appTime)
    {
        var assets = ctx.Assets;
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, appTime, Palette.MarqueeAmber);
        DrawScreenHeader(assets, Localization.T("cred.title"), Palette.MarqueeAmber);

        Rectangle card = new(180, 108, 920, 540);
        DrawHelpers.DrawPanel(card, Palette.CabinetIndigo, Palette.MarqueeAmber, 0.05f, 2f);

        if (assets.TryGetTexture("hub_hero", out Texture2D hero))
        {
            DrawHelpers.DrawCoverTexture(hero, new Rectangle(196, 124, 888, 210), Palette.WithAlpha(Color.White, 195));
            Raylib.DrawRectangleGradientV(196, 224, 888, 110, Palette.WithAlpha(Palette.CabinetIndigo, 0), Palette.CabinetIndigo);
        }

        DrawHelpers.DrawCenteredText(assets.DisplayFont, "GAME MACHINE — 100 ARCADE LEGENDS COMPLETE EDITION", 640, 348, 36, 1.4f, Palette.MarqueeAmber);
        DrawHelpers.DrawCenteredText(assets.BodyBoldFont, Localization.T("app.tagline"), 640, 392, 18, 0.5f, Palette.WarmIvory);

        Rectangle creditBox = new(240, 434, 800, 92);
        DrawHelpers.DrawPanel(creditBox, Palette.AnodizedSteel, Palette.PhosphorMint, 0.14f, 1.6f);
        DrawHelpers.DrawCenteredText(assets.DisplayFont, "ARIANA MISCHA FADHILA", 640, 446, 34, 1.8f, Palette.PhosphorMint);
        DrawHelpers.DrawCenteredText(assets.BodyBoldFont, "SYUBADUBIN STUDIOS", 640, 484, 18, 1.5f, Palette.WarmIvory);
        DrawHelpers.DrawCenteredText(assets.BodyFont, Localization.T("app.credit.full"), 640, 506, 14, 0.4f, Palette.MutedSlate);

        DrawHelpers.DrawCenteredText(assets.MonoFont,
            "100 Built-in Games · Modding SDK · 8 Blender 3D Models · 9 Rodin 2D Arts · 5 Shader Packs · Live Services + SignalR",
            640, 558, 13.5f, 0.3f, Palette.ElectricCobalt);
        DrawHelpers.DrawCenteredText(assets.MonoFont, "Multi-Platform Release v4.0 Complete (Windows · Linux/Steam Deck · macOS · Mobile/Handheld Ready)", 640, 586, 13.5f, 0.4f, Palette.MutedSlate);
        DrawHelpers.DrawCenteredText(assets.MonoFont, Localization.T("cred.back"), 640, 682, 15, 0.8f, Palette.WarmIvory);
    }

    private static void DrawScreenHeader(AssetManager assets, string title, Color accent)
    {
        Raylib.DrawRectangle(0, 0, GameContext.Width, 68, Palette.WithAlpha(Palette.CabinetIndigo, 245));
        Raylib.DrawLineEx(new Vector2(0, 68), new Vector2(GameContext.Width, 68), 2f, accent);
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
