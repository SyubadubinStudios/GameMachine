using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Unlockable Cabinet Skins &amp; DLC Visual Packs (purchased with earned Arcade Tokens).
/// Dynamically transforms Hub highlights, cabinet bezel lighting, and 3D turntable rim glow!
/// </summary>
public sealed record CabinetSkin(
    string Id,
    string NameEn,
    string NameId,
    string DescEn,
    string DescId,
    int CostTokens,
    Color PrimaryAccent,
    Color SecondaryAccent,
    Color CabinetTint,
    Color GridTint);

public static class CabinetSkins
{
    public static readonly IReadOnlyList<CabinetSkin> All = new[]
    {
        new CabinetSkin("midnight-candy", "Midnight Candy", "Permen Tengah Malam",
            "Signature Japanese Candy Cabinet indigo lacquer with warm marquee amber.",
            "Laker indigo khas kabinet arcade Jepang dengan sorotan kuning amber hangat.",
            0, Palette.MarqueeAmber, Palette.PhosphorMint, Color.White, Palette.MarqueeAmber),

        new CabinetSkin("cyber-emerald", "Cyber Emerald", "Zamrud Siber",
            "High-contrast phosphor mint marquee deck with electric cobalt highlights.",
            "Dek marquee hijau fosfor kontras tinggi dengan sorotan kobalt elektrik.",
            150, Palette.PhosphorMint, Palette.ElectricCobalt, new Color(210, 255, 238, 255), Palette.PhosphorMint),

        new CabinetSkin("crimson-famicom", "Crimson Arcade", "Merah Klasik",
            "Iconic fiery crimson coin-op bezel paired with gold arcade trim.",
            "Bezel koin-op merah menyala ikonik dipadukan aksen emas arcade.",
            200, Palette.CandyRed, Palette.MarqueeAmber, new Color(255, 212, 216, 255), Palette.CandyRed),

        new CabinetSkin("golden-champ", "Golden Champion", "Juara Emas",
            "Championship esports gold lacquer reserved for Syubadubin tournament legends.",
            "Laker emas kejuaraan esports khusus untuk legenda turnamen Syubadubin.",
            350, Palette.MarqueeAmber, Palette.SunsetCoral, new Color(255, 238, 195, 255), Palette.SunsetCoral),

        new CabinetSkin("holo-violet", "Holo Synthwave", "Holo Synthwave",
            "Twilight neon violet marquee canopy with phosphor cyan accents.",
            "Kanopi marquee ungu neon senja dengan aksen sian fosfor.",
            250, Palette.RoyalViolet, Palette.PhosphorMint, new Color(234, 218, 255, 255), Palette.RoyalViolet),

        new CabinetSkin("stealth-cobalt", "Stealth Cobalt", "Kobalt Siluman",
            "Deep anodized titanium finish illuminated by cool sapphire plasma.",
            "Lapisan titanium gelap yang diterangi cahaya plasma safir sejuk.",
            300, Palette.ElectricCobalt, Palette.WarmIvory, new Color(205, 226, 255, 255), Palette.ElectricCobalt)
    };

    public static CabinetSkin GetById(string? id) =>
        All.FirstOrDefault(s => s.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}
