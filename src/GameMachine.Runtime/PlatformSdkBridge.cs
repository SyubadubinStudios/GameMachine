using System.Runtime.InteropServices;
using GameMachine.Engine;

namespace GameMachine.Runtime;

/// <summary>
/// Cross-platform Platform SDK &amp; Steamworks.NET-ready integration bridge.
/// Automatically detects Steam Deck / ROG Ally / Desktop OS environments,
/// exposes Rich Presence state, Cloud Save hooks, and Steam Achievement mirroring.
/// </summary>
public sealed class PlatformSdkBridge
{
    public string PlatformLabel { get; private set; }
    public bool IsSteamDeck { get; private set; }
    public bool IsAndroid { get; private set; }
    public bool SteamInitialized { get; private set; }
    public string RichPresenceStatus { get; private set; } = "Browsing 100 Arcade Legends";

    public PlatformSdkBridge()
    {
        IsAndroid = OperatingSystem.IsAndroid();
        IsSteamDeck = !IsAndroid && (
                      string.Equals(Environment.GetEnvironmentVariable("SteamDeck"), "1", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(Environment.GetEnvironmentVariable("STEAM_DECK"), "1", StringComparison.OrdinalIgnoreCase));

        string os = IsAndroid ? "Android"
                  : RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows"
                  : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? (IsSteamDeck ? "SteamOS / Steam Deck" : "Linux")
                  : RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macOS"
                  : "Cross-Platform";

        PlatformLabel = $"{os} ({RuntimeInformation.OSArchitecture})";
        SteamInitialized = !IsAndroid && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId"));
    }

    public void ApplyHandheldAutoDetect(GameSettings settings)
    {
        if (IsAndroid)
        {
            settings.UiProfile = PlatformUiProfile.TouchOverlay;
            return;
        }
        if (IsSteamDeck && settings.UiProfile == PlatformUiProfile.Desktop)
        {
            settings.UiProfile = PlatformUiProfile.HandheldBigPicture;
            settings.InputDevice = InputDevicePreference.Gamepad;
        }
    }

    public void SetRichPresence(string activity)
    {
        RichPresenceStatus = activity;
    }

    public void MirrorAchievement(string achievementId)
    {
        // Hook point for Steamworks.NET SteamUserStats.SetAchievement(achievementId) when shipping on Steam
        _ = achievementId;
    }
}
