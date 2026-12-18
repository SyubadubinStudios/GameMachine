using System.Numerics;
using GameMachine.Engine;
using Raylib_cs;

namespace GameMachine.Runtime;

/// <summary>
/// Unified arcade HUD, Pause menu, Victory/Game-Over rank screen rendered across all 20 games.
/// </summary>
public static class GameHudRenderer
{
    public static void DrawGameplayHud(GameContext ctx, IArcadeGame game, float time)
    {
        var assets = ctx.Assets;
        var accent = game.Descriptor.AccentColor;

        // Top anodized telemetry rail
        Raylib.DrawRectangle(0, 0, GameContext.Width, 54, Palette.WithAlpha(Palette.CabinetVoid, 224));
        Raylib.DrawLineEx(new Vector2(0, 54), new Vector2(GameContext.Width, 54), 1.5f, Palette.WithAlpha(accent, 140));

        // Left: Game Title + Wave/Stage
        Raylib.DrawTextEx(assets.DisplayFont, game.Descriptor.Title.ToUpperInvariant(), new Vector2(18, 8), 26, 1.2f, Palette.WarmIvory);
        Raylib.DrawTextEx(assets.MonoFont, $"{Localization.T("hud.stage")} {ctx.Wave}", new Vector2(18, 35), 14, 0.8f, accent);

        // Center-Left: Score & High Score
        Raylib.DrawTextEx(assets.BodyFont, Localization.T("hud.score"), new Vector2(280, 6), 13, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, ctx.Score.ToString("N0"), new Vector2(280, 22), 24, 1f, Palette.WarmIvory);

        Raylib.DrawTextEx(assets.BodyFont, Localization.T("hud.high"), new Vector2(440, 6), 13, 0.8f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, ctx.HighScore.ToString("N0"), new Vector2(440, 22), 20, 1f, Palette.MarqueeAmber);

        // Center: Dynamic Combo Flame Badge
        if (ctx.Combo >= 2)
        {
            float pulse = 1f + 0.08f * MathF.Sin(time * 14f);
            Rectangle cr = new(596, 8, 134, 38);
            Raylib.DrawRectangleRounded(cr, 0.35f, 8, Palette.WithAlpha(accent, 48));
            Raylib.DrawRectangleRoundedLinesEx(cr, 0.35f, 8, 1.8f, accent);
            Raylib.DrawTextEx(assets.DisplayFont, $"{ctx.Combo}x {Localization.T("hud.combo")}",
                new Vector2(cr.X + 12, cr.Y + 6), 24 * pulse, 1f, Palette.WarmIvory);
        }
        else
        {
            string obj = game.GetObjectiveText(ctx);
            if (!string.IsNullOrEmpty(obj))
                Raylib.DrawTextEx(assets.BodyFont, obj, new Vector2(580, 18), 16, 0.5f, Palette.MutedSlate);
        }

        // Right-Center: Dash + Ultimate Meter
        float ultPct = ctx.UltimateCharge / 100f;
        bool ultReady = ctx.IsUltimateReady;
        Color ultCol = ultReady
            ? Palette.Lerp(Palette.MarqueeAmber, Palette.WarmIvory, 0.5f + 0.5f * MathF.Sin(time * 9f))
            : Palette.PhosphorMint;

        Raylib.DrawTextEx(assets.MonoFont, ultReady ? Localization.T("hud.ult_ready") : Localization.T("hud.ultimate"),
            new Vector2(880, 7), 13, 0.8f, ultReady ? Palette.MarqueeAmber : Palette.MutedSlate);
        DrawHelpers.DrawProgressBar(new Rectangle(880, 25, 168, 18), ultPct, ultCol, Palette.AnodizedSteel, Palette.HairlineBorder);

        // Dash pip
        bool dashOk = ctx.IsDashReady;
        DrawHelpers.DrawBadge(new Vector2(1060, 18), Localization.T("hud.dash"), assets.MonoFont,
            dashOk ? Palette.WithAlpha(Palette.PhosphorMint, 48) : Palette.AnodizedSteel,
            dashOk ? Palette.PhosphorMint : Palette.MutedSlate, 14f);

        // Far Right: Lives Pips
        int drawLives = Math.Clamp(ctx.Lives, 0, 5);
        for (int i = 0; i < drawLives; i++)
        {
            float lx = GameContext.Width - 26f - i * 24f;
            Raylib.DrawCircleV(new Vector2(lx, 27f), 8.5f, Palette.CandyRed);
            Raylib.DrawCircleV(new Vector2(lx - 2f, 25f), 2.5f, Palette.WarmIvory);
        }

        // GGPO Rollback Netplay live telemetry pill (when active)
        if (ctx.LiveService?.Netplay.IsActive == true)
        {
            var t = ctx.LiveService.Netplay.GetTelemetry();
            string modeTag = t.IsLoopback ? "SIM" : "LIVE";
            string netText = $"NETPLAY {modeTag} · {t.RoomCode} · {t.PingMs}ms · DELAY:{t.InputDelayFrames}f · RB:{t.TotalRollbacks} · F:{t.CurrentFrame:D4}";
            Vector2 nSz = Raylib.MeasureTextEx(assets.MonoFont, netText, 13f, 0.5f);
            float pillW = nSz.X + 34f;
            Rectangle pill = new((GameContext.Width - pillW) * 0.5f, GameContext.Height - 56, pillW, 24);
            Color pillCol = t.TotalRollbacks > 0 ? Palette.MarqueeAmber : Palette.PhosphorMint;
            DrawHelpers.DrawPanel(pill, Palette.WithAlpha(Palette.CabinetVoid, 232), pillCol, 0.45f, 1.4f);
            Raylib.DrawCircle((int)pill.X + 12, (int)(pill.Y + 12), 4f, pillCol);
            Raylib.DrawTextEx(assets.MonoFont, netText, new Vector2(pill.X + 22, pill.Y + 5), 13f, 0.5f, Palette.WarmIvory);
        }

        // Subtle bottom control hint strip
        string hint = game.Descriptor.ControlsHint(ctx.Settings.InputDevice);
        Raylib.DrawRectangle(0, GameContext.Height - 26, GameContext.Width, 26, Palette.WithAlpha(Palette.CabinetVoid, 180));
        Raylib.DrawTextEx(assets.MonoFont, hint, new Vector2(16, GameContext.Height - 21), 13, 0.6f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, "[ESC/P] PAUSE   [F12] SHOT", new Vector2(GameContext.Width - 245, GameContext.Height - 21), 13, 0.6f, Palette.MutedSlate);
    }

    public static void DrawPauseOverlay(GameContext ctx, int selectedIdx, float time)
    {
        var assets = ctx.Assets;
        Raylib.DrawRectangle(0, 0, GameContext.Width, GameContext.Height, Palette.WithAlpha(Palette.CabinetVoid, 200));

        Rectangle box = new(440, 190, 400, 340);
        DrawHelpers.DrawPanel(box, Palette.CabinetIndigo, Palette.MarqueeAmber, 0.08f, 2f);
        DrawHelpers.DrawCenteredText(assets.DisplayFont, Localization.T("hud.paused"), 640, 214, 42, 2f, Palette.MarqueeAmber);

        string[] items = { Localization.T("hud.resume"), Localization.T("hud.restart"), Localization.T("hud.return_hub") };
        for (int i = 0; i < items.Length; i++)
        {
            Rectangle btn = new(480, 286 + i * 72, 320, 52);
            DrawHelpers.DrawArcadeButton(btn, items[i], assets.DisplayFont, i == selectedIdx, Palette.MarqueeAmber, time);
        }
    }

    public static void DrawEndOverlay(GameContext ctx, IArcadeGame game, float time)
    {
        var assets = ctx.Assets;
        Raylib.DrawRectangle(0, 0, GameContext.Width, GameContext.Height, Palette.WithAlpha(Palette.CabinetVoid, 210));

        bool win = ctx.IsVictory;
        Color accent = win ? Palette.PhosphorMint : Palette.CandyRed;
        Rectangle box = new(380, 150, 520, 420);
        DrawHelpers.DrawPanel(box, Palette.CabinetIndigo, accent, 0.08f, 2.2f);

        DrawHelpers.DrawCenteredText(assets.DisplayFont, win ? Localization.T("hud.victory") : Localization.T("hud.game_over"),
            640, 178, 52, 2.5f, accent);
        DrawHelpers.DrawCenteredText(assets.BodyBoldFont, game.Descriptor.Title, 640, 236, 20, 1f, Palette.WarmIvory);

        // Score & Grade badge
        Rectangle statBox = new(420, 280, 440, 140);
        DrawHelpers.DrawPanel(statBox, Palette.AnodizedSteel, Palette.HairlineBorder, 0.1f, 1.2f);

        Raylib.DrawTextEx(assets.BodyFont, Localization.T("hud.score"), new Vector2(444, 298), 16, 0.6f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, ctx.Score.ToString("N0"), new Vector2(444, 320), 34, 1f, Palette.WarmIvory);

        Raylib.DrawTextEx(assets.BodyFont, $"MAX {Localization.T("hud.combo")}", new Vector2(444, 366), 15, 0.6f, Palette.MutedSlate);
        Raylib.DrawTextEx(assets.MonoFont, $"{ctx.MaxCombo}x", new Vector2(444, 386), 22, 1f, Palette.PhosphorMint);

        // Big Grade Stamp
        string grade = ctx.ComputeGrade();
        Color gradeCol = grade == "S" ? Palette.MarqueeAmber : (grade == "A" ? Palette.PhosphorMint : Palette.ElectricCobalt);
        Raylib.DrawCircleLines(785, 350, 46, gradeCol);
        Raylib.DrawCircle(785, 350, 42, Palette.WithAlpha(gradeCol, 36));
        DrawHelpers.DrawCenteredText(assets.DisplayFont, grade, 785, 322, 56, 1f, gradeCol);

        if (ctx.Score > 0 && ctx.Score >= ctx.HighScore)
        {
            DrawHelpers.DrawCenteredText(assets.BodyBoldFont, Localization.T("hud.new_record"), 640, 438, 19, 1.2f, Palette.MarqueeAmber);
        }

        // Clickable / tappable action buttons on End Overlay (also triggered via ENTER / ESC)
        DrawHelpers.DrawArcadeButton(new Rectangle(414, 488, 214, 52), Localization.T("hud.restart"), assets.DisplayFont, true, accent, time);
        DrawHelpers.DrawArcadeButton(new Rectangle(652, 488, 214, 52), Localization.T("hud.return_hub"), assets.DisplayFont, false, Palette.MarqueeAmber, time);
    }
}
