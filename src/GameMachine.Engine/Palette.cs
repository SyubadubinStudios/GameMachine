using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Midnight Candy Cabinet & Illuminated Marquee visual token palette.
/// Grounded in lacquered Japanese arcade cabinets, anodized steel decks, warm tungsten CRT ivory,
/// illuminated marquee amber, candy-button vermilion, and phosphor mint telemetry.
/// </summary>
public static class Palette
{
    public static readonly Color CabinetVoid    = new(12, 15, 26, 255);    // #0C0F1A Deep arcade hall
    public static readonly Color CabinetIndigo  = new(17, 21, 36, 255);    // #111524 Lacquered cabinet shell
    public static readonly Color AnodizedSteel  = new(27, 33, 54, 255);    // #1B2136 Brushed control panel
    public static readonly Color PanelElevated  = new(36, 44, 71, 255);    // #242C47 Raised card surface
    public static readonly Color HairlineBorder = new(56, 68, 104, 255);   // #384468 Tactile metallic seam
    public static readonly Color WarmIvory      = new(245, 239, 226, 255); // #F5EFE2 Primary CRT ink
    public static readonly Color MutedSlate     = new(156, 168, 198, 255); // #9CA8C6 Secondary label ink
    public static readonly Color MarqueeAmber   = new(255, 181, 46, 255);  // #FFB52E Illuminated marquee focus
    public static readonly Color AmberDeep      = new(209, 130, 18, 255);  // #D18212 Button bevel shadow
    public static readonly Color CandyRed       = new(255, 71, 87, 255);   // #FF4757 Arcade action / P1 / danger
    public static readonly Color PhosphorMint   = new(44, 234, 163, 255);  // #2CEAA3 Live telemetry / P2 / boost
    public static readonly Color ElectricCobalt = new(74, 158, 255, 255);  // #4A9EFF Shield / racing accent
    public static readonly Color SunsetCoral    = new(255, 118, 87, 255);  // #FF7657 Dusk horizon / retro flame
    public static readonly Color RoyalViolet    = new(166, 114, 255, 255); // #A672FF Ultimate / synth accents

    public static Color WithAlpha(Color c, byte alpha) => new(c.R, c.G, c.B, alpha);
    public static Color WithAlphaF(Color c, float alpha) => new(c.R, c.G, c.B, (byte)Math.Clamp(alpha * 255f, 0f, 255f));

    public static Color Lerp(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)(a.A + (b.A - a.A) * t));
    }

    public static Color ForCategory(string categoryKey) => categoryKey switch
    {
        "classic"   => MarqueeAmber,
        "beatemup"  => CandyRed,
        "fighting"  => SunsetCoral,
        "rungun"    => PhosphorMint,
        "racing"    => ElectricCobalt,
        "lightgun"  => RoyalViolet,
        _           => MarqueeAmber
    };
}
