using System.Text.Json;

namespace GameMachine.Engine;

public enum InputDevicePreference
{
    KeyboardMouse = 0,
    Gamepad = 1
}

public enum KeyboardPreset
{
    WasdDefault = 0,
    ArrowsClassic = 1
}

public enum ShaderPackId
{
    CandyHdr = 0,
    ArcadeCrt = 1,
    NeonSynthwave = 2,
    EmeraldMatrix = 3,
    PocketAmber = 4
}

public enum PlatformUiProfile
{
    Desktop = 0,
    HandheldBigPicture = 1, // Steam Deck / ROG Ally / Legion Go
    TouchOverlay = 2        // Mobile / Tablet Ready Layout
}

/// <summary>
/// Persistent cross-platform Game Machine configuration.
/// Default input device is Keyboard &amp; Mouse; Gamepad, Shader Packs, Handheld Mode &amp; Online Sync are configurable in Options.
/// </summary>
public sealed class GameSettings
{
    public InputDevicePreference InputDevice { get; set; } = InputDevicePreference.KeyboardMouse;
    public KeyboardPreset KeyboardLayout { get; set; } = KeyboardPreset.WasdDefault;
    public int GamepadIndex { get; set; } = 0;
    public float GamepadDeadzone { get; set; } = 0.22f;

    public AppLanguage Language { get; set; } = AppLanguage.English;
    public ShaderPackId ShaderPack { get; set; } = ShaderPackId.CandyHdr;
    public PlatformUiProfile UiProfile { get; set; } = PlatformUiProfile.Desktop;

    public float MasterVolume { get; set; } = 0.80f;
    public float MusicVolume { get; set; } = 0.65f;
    public float SfxVolume { get; set; } = 0.85f;

    public int TargetFps { get; set; } = 120;
    public bool Fullscreen { get; set; } = false;
    public bool EnableBloom { get; set; } = true;
    public bool EnableCrtOverlay { get; set; } = false;
    public float ScreenShakeScale { get; set; } = 1.0f;

    public bool EnableOnlineSync { get; set; } = true;
    public string ActiveSkinId { get; set; } = "midnight-candy";
    public string PlayerName { get; set; } = "ARIANA";
    public string LiveServiceUrl { get; set; } = "http://localhost:5180";

    public static string? CustomConfigRoot { get; set; }

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static string GetConfigDirectory()
    {
        if (!string.IsNullOrWhiteSpace(CustomConfigRoot))
        {
            Directory.CreateDirectory(CustomConfigRoot);
            return CustomConfigRoot;
        }

        string baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SyubadubinStudios",
            "GameMachine");
        Directory.CreateDirectory(baseDir);
        return baseDir;
    }

    public static string GetSettingsPath() => Path.Combine(GetConfigDirectory(), "settings.json");

    public static GameSettings Load()
    {
        try
        {
            string path = GetSettingsPath();
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<GameSettings>(json, JsonOpts);
                if (loaded is not null)
                {
                    Localization.Current = loaded.Language;
                    return loaded;
                }
            }
        }
        catch { }

        var defaults = new GameSettings();
        Localization.Current = defaults.Language;
        return defaults;
    }

    public void Save()
    {
        Localization.Current = Language;
        try
        {
            File.WriteAllText(GetSettingsPath(), JsonSerializer.Serialize(this, JsonOpts));
        }
        catch { }
    }
}
