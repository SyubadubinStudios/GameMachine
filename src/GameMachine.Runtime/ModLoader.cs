using System.Text.Json;
using GameMachine.Engine;
using Raylib_cs;

namespace GameMachine.Runtime;

/// <summary>
/// Community Mod Cartridge manifest format (Mods/&lt;mod-folder&gt;/mod.json).
/// Enables community creators to ship custom arcade games, rules, palettes, and bosses
/// without recompiling Game Machine.
/// </summary>
public sealed class ModCartridgeManifest
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = "Community Modder";
    public string Version { get; set; } = "1.0.0";
    public string SubtitleEn { get; set; } = "Community Mod Cartridge";
    public string SubtitleId { get; set; } = "Kartrid Mod Komunitas";
    public string DescriptionEn { get; set; } = "Custom community-authored Game Machine cartridge.";
    public string DescriptionId { get; set; } = "Kartrid game kustom buatan komunitas Game Machine.";
    public string BaseTemplate { get; set; } = "twinstick"; // twinstick | racer3d | shmup | brick | brawler | fighter | lightgun3d
    public string AccentHex { get; set; } = "#2CEAA3";
    public string BossName { get; set; } = "MOD OVERLORD";
    public bool SupportsTwoPlayer { get; set; } = true;
    public float SpeedMultiplier { get; set; } = 1.0f;
}

public static class ModLoader
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public static string? CustomModsRoot { get; set; }

    public static string ResolveModsDirectory()
    {
        if (!string.IsNullOrWhiteSpace(CustomModsRoot) && Directory.Exists(CustomModsRoot))
            return CustomModsRoot;

        string c1 = Path.Combine(AppContext.BaseDirectory, "Mods");
        if (Directory.Exists(c1)) return c1;
        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6; i++)
        {
            string probe = Path.Combine(dir, "Mods");
            if (Directory.Exists(probe)) return probe;
            var p = Directory.GetParent(dir);
            if (p is null) break;
            dir = p.FullName;
        }
        return c1;
    }

    public static List<ModCartridgeManifest> DiscoverManifests(string? customDir = null)
    {
        var list = new List<ModCartridgeManifest>();
        string root = customDir ?? ResolveModsDirectory();
        if (!Directory.Exists(root)) return list;

        foreach (string file in Directory.EnumerateFiles(root, "mod.json", SearchOption.AllDirectories))
        {
            try
            {
                var manifest = JsonSerializer.Deserialize<ModCartridgeManifest>(File.ReadAllText(file), JsonOpts);
                if (manifest is not null && ValidateManifest(manifest, out _))
                    list.Add(manifest);
            }
            catch { }
        }
        return list;
    }

    public static bool ValidateManifest(ModCartridgeManifest m, out string error)
    {
        if (string.IsNullOrWhiteSpace(m.Id) || m.Id.Length > 48) { error = "Invalid mod Id"; return false; }
        if (string.IsNullOrWhiteSpace(m.Title) || m.Title.Length > 48) { error = "Invalid mod Title"; return false; }
        if (m.SpeedMultiplier is < 0.5f or > 2.5f) { error = "SpeedMultiplier must be 0.5..2.5"; return false; }
        error = string.Empty;
        return true;
    }

    public static Color ParseHex(string hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        string s = hex.Trim().TrimStart('#');
        if (s.Length == 6 &&
            byte.TryParse(s[0..2], System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
            byte.TryParse(s[2..4], System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
            byte.TryParse(s[4..6], System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            return new Color(r, g, b, (byte)255);
        }
        return fallback;
    }
}
