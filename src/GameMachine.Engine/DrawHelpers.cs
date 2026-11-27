using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Tactile Midnight Candy Cabinet UI drawing helpers (beveled anodized panels, keycaps,
/// illuminated arcade buttons, crisp cropped artwork covers, and dynamic glow bars).
/// </summary>
public static class DrawHelpers
{
    public static void DrawPanel(Rectangle rect, Color fill, Color border, float roundness = 0.08f, float borderThick = 1.5f)
    {
        Raylib.DrawRectangleRounded(rect, roundness, 8, fill);
        // Subtle anodized top specular highlight
        Raylib.DrawLineEx(
            new Vector2(rect.X + 8f, rect.Y + 1.5f),
            new Vector2(rect.X + rect.Width - 8f, rect.Y + 1.5f),
            1.2f,
            Palette.WithAlpha(Palette.WarmIvory, 28));
        Raylib.DrawRectangleRoundedLinesEx(rect, roundness, 8, borderThick, border);
    }

    public static void DrawArcadeButton(Rectangle rect, string label, Font font, bool focused, Color accent, float pulseTime)
    {
        float glow = focused ? (0.55f + 0.45f * MathF.Sin(pulseTime * 5.2f)) : 0f;
        if (focused)
        {
            var outer = new Rectangle(rect.X - 4, rect.Y - 4, rect.Width + 8, rect.Height + 8);
            Raylib.DrawRectangleRounded(outer, 0.22f, 10, Palette.WithAlphaF(accent, 0.20f + 0.12f * glow));
        }

        // Physical depth shadow
        var shadow = new Rectangle(rect.X, rect.Y + 4, rect.Width, rect.Height);
        Raylib.DrawRectangleRounded(shadow, 0.20f, 10, Palette.WithAlpha(Color.Black, 150));

        Color fill = focused ? accent : Palette.PanelElevated;
        Color ink = focused ? Palette.CabinetVoid : Palette.WarmIvory;
        Color edge = focused ? Palette.WarmIvory : Palette.HairlineBorder;

        Raylib.DrawRectangleRounded(rect, 0.20f, 10, fill);
        Raylib.DrawRectangleRoundedLinesEx(rect, 0.20f, 10, focused ? 2.2f : 1.4f, edge);

        float fontSize = MathF.Min(26f, rect.Height * 0.52f);
        Vector2 sz = Raylib.MeasureTextEx(font, label, fontSize, 1.5f);
        Vector2 pos = new(rect.X + (rect.Width - sz.X) * 0.5f, rect.Y + (rect.Height - sz.Y) * 0.5f + 1f);
        Raylib.DrawTextEx(font, label, pos, fontSize, 1.5f, ink);
    }

    public static void DrawBadge(Vector2 topLeft, string text, Font font, Color bg, Color fg, float fontSize = 15f)
    {
        Vector2 sz = Raylib.MeasureTextEx(font, text, fontSize, 1f);
        Rectangle r = new(topLeft.X, topLeft.Y, sz.X + 14f, sz.Y + 6f);
        Raylib.DrawRectangleRounded(r, 0.35f, 6, bg);
        Raylib.DrawTextEx(font, text, new Vector2(r.X + 7f, r.Y + 3f), fontSize, 1f, fg);
    }

    public static void DrawCoverTexture(Texture2D tex, Rectangle dest, Color tint)
    {
        if (tex.Id == 0) return;
        float srcAspect = (float)tex.Width / Math.Max(1, tex.Height);
        float dstAspect = dest.Width / Math.Max(1f, dest.Height);

        Rectangle src;
        if (srcAspect > dstAspect)
        {
            float cropW = tex.Height * dstAspect;
            src = new Rectangle((tex.Width - cropW) * 0.5f, 0f, cropW, tex.Height);
        }
        else
        {
            float cropH = tex.Width / dstAspect;
            src = new Rectangle(0f, (tex.Height - cropH) * 0.5f, tex.Width, cropH);
        }
        Raylib.DrawTexturePro(tex, src, dest, Vector2.Zero, 0f, tint);
    }

    public static void DrawProgressBar(Rectangle rect, float value01, Color fill, Color bg, Color border)
    {
        value01 = Math.Clamp(value01, 0f, 1f);
        Raylib.DrawRectangleRounded(rect, 0.45f, 6, bg);
        if (value01 > 0.005f)
        {
            var inner = new Rectangle(rect.X + 2f, rect.Y + 2f, MathF.Max(4f, (rect.Width - 4f) * value01), rect.Height - 4f);
            Raylib.DrawRectangleRounded(inner, 0.45f, 6, fill);
        }
        Raylib.DrawRectangleRoundedLinesEx(rect, 0.45f, 6, 1.2f, border);
    }

    public static void DrawCenteredText(Font font, string text, float centerX, float y, float size, float spacing, Color color)
    {
        Vector2 sz = Raylib.MeasureTextEx(font, text, size, spacing);
        Raylib.DrawTextEx(font, text, new Vector2(centerX - sz.X * 0.5f, y), size, spacing, color);
    }

    public static void DrawGridBackdrop(int width, int height, float time, Color lineColor)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        // Subtle architectural cabinet blueprint grid
        int step = 48;
        Color grid = Palette.WithAlpha(lineColor, 16);
        for (int x = 0; x < width; x += step)
            Raylib.DrawLine(x, 0, x, height, grid);
        for (int y = 0; y < height; y += step)
            Raylib.DrawLine(0, y, width, y, grid);

        // Warm marquee ambient illumination near top edge
        Raylib.DrawRectangleGradientV(0, 0, width, 160,
            Palette.WithAlpha(Palette.MarqueeAmber, 22),
            Palette.WithAlpha(Palette.CabinetVoid, 0));

        // Gentle sweeping highlight bar
        float sweepY = ((time * 26f) % (height + 160f)) - 80f;
        Raylib.DrawRectangleGradientV(0, (int)sweepY, width, 90,
            Palette.WithAlpha(Palette.PhosphorMint, 0),
            Palette.WithAlpha(Palette.PhosphorMint, 8));
    }
}
