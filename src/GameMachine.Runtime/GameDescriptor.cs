using GameMachine.Engine;
using Raylib_cs;

namespace GameMachine.Runtime;

public enum GameCategory
{
    Classic,
    BeatEmUp,
    Fighting,
    RunAndGun,
    Racing,
    LightGun,
    Mods
}

public static class GameCategoryExtensions
{
    public static string ToKey(this GameCategory cat) => cat switch
    {
        GameCategory.Classic   => "classic",
        GameCategory.BeatEmUp  => "beatemup",
        GameCategory.Fighting  => "fighting",
        GameCategory.RunAndGun => "rungun",
        GameCategory.Racing    => "racing",
        GameCategory.LightGun  => "lightgun",
        GameCategory.Mods      => "mods",
        _                      => "classic"
    };

    public static string ToLocKey(this GameCategory cat) => "cat." + cat.ToKey();

    public static Color ToAccent(this GameCategory cat) => Palette.ForCategory(cat.ToKey());
}

public sealed record GameDescriptor(
    string Id,
    string Title,
    string SubtitleEn,
    string SubtitleId,
    string DescriptionEn,
    string DescriptionId,
    GameCategory Category,
    bool Is3D,
    bool SupportsTwoPlayer,
    string ArtTextureKey,
    string ModelKey,
    Color AccentColor,
    string ControlsKbEn,
    string ControlsKbId,
    string ControlsPadEn,
    string ControlsPadId,
    Func<IArcadeGame> Factory)
{
    public string Subtitle => Localization.Pick(SubtitleEn, SubtitleId);
    public string Description => Localization.Pick(DescriptionEn, DescriptionId);
    public string ControlsHint(InputDevicePreference device) => device == InputDevicePreference.Gamepad
        ? Localization.Pick(ControlsPadEn, ControlsPadId)
        : Localization.Pick(ControlsKbEn, ControlsKbId);
}
