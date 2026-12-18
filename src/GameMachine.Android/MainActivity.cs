using System.Runtime.InteropServices;
using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Util;
using Android.Views;
using GameMachine.Engine;
using GameMachine.Launcher;
using GameMachine.Runtime;

namespace GameMachine.Android;

/// <summary>
/// Android NativeActivity host bridging Raylib 5.5 OpenGL ES 3.0 + OpenSL ES + Multi-Touch
/// directly into the shared .NET Game Machine LauncherApp runtime.
/// Created by Ariana Mischa Fadhila — Syubadubin Studios.
/// </summary>
[Activity(
    Name = "com.syubadubinstudios.gamemachine.MainActivity",
    Label = "@string/app_name",
    MainLauncher = true,
    Icon = "@mipmap/ic_launcher",
    RoundIcon = "@mipmap/ic_launcher_round",
    Theme = "@android:style/Theme.NoTitleBar.Fullscreen",
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ResizeableActivity = false,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges =
        ConfigChanges.Orientation |
        ConfigChanges.KeyboardHidden |
        ConfigChanges.ScreenSize |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.ScreenLayout |
        ConfigChanges.Navigation |
        ConfigChanges.Keyboard |
        ConfigChanges.Density,
    Exported = true)]
[MetaData("android.app.lib_name", Value = "raylib")]
public class MainActivity : NativeActivity
{
    private const string LogTag = "GameMachine";
    private const string AssetStampVersion = "2.2.0-b220-r2";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ManagedMainDelegate();

    // Pinned static delegate so GC never relocates the reverse P/Invoke trampoline
    private static readonly ManagedMainDelegate ManagedEntryDelegate = RunGameMachine;

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl)]
    private static extern void GameMachine_RegisterMain(IntPtr callback);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        try
        {
            ConfigureImmersiveDisplay();
            PrepareExtractedContent();

            // Register our managed entry point inside libraylib.so BEFORE NativeActivity loads ANativeActivity_onCreate
            IntPtr fnPtr = Marshal.GetFunctionPointerForDelegate(ManagedEntryDelegate);
            GameMachine_RegisterMain(fnPtr);
            Log.Info(LogTag, "Registered managed GameMachine entry callback successfully.");
        }
        catch (Exception ex)
        {
            Log.Error(LogTag, $"OnCreate setup error: {ex}");
        }

        base.OnCreate(savedInstanceState);
        ConfigureImmersiveDisplay();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
            ConfigureImmersiveDisplay();
    }

    private void ConfigureImmersiveDisplay()
    {
        try
        {
            Window?.AddFlags(WindowManagerFlags.KeepScreenOn | WindowManagerFlags.Fullscreen);
            if (OperatingSystem.IsAndroidVersionAtLeast(28) && Window?.Attributes is not null)
            {
                Window.Attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            }
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
#pragma warning disable CA1422
                Window?.SetDecorFitsSystemWindows(false);
#pragma warning restore CA1422
                var controller = Window?.InsetsController;
                if (controller is not null)
                {
                    controller.Hide(WindowInsets.Type.StatusBars() | WindowInsets.Type.NavigationBars());
                    controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                }
            }
            else if (Window?.DecorView is not null)
            {
#pragma warning disable CA1422, CS0618
                Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(
                    SystemUiFlags.LayoutStable |
                    SystemUiFlags.LayoutHideNavigation |
                    SystemUiFlags.LayoutFullscreen |
                    SystemUiFlags.HideNavigation |
                    SystemUiFlags.Fullscreen |
                    SystemUiFlags.ImmersiveSticky);
#pragma warning restore CA1422, CS0618
            }
        }
        catch (Exception ex)
        {
            Log.Warn(LogTag, $"Immersive display config note: {ex.Message}");
        }
    }

    private void PrepareExtractedContent()
    {
        string internalRoot = FilesDir?.AbsolutePath
            ?? throw new InvalidOperationException("Android internal FilesDir unavailable.");

        string assetsOut = Path.Combine(internalRoot, "Assets");
        string modsOut = Path.Combine(internalRoot, "Mods");
        string configOut = Path.Combine(internalRoot, "Config");
        string stampFile = Path.Combine(internalRoot, ".gm_asset_stamp");

        Directory.CreateDirectory(configOut);

        bool needsExtract = !File.Exists(stampFile)
            || !string.Equals(File.ReadAllText(stampFile).Trim(), AssetStampVersion, StringComparison.Ordinal)
            || !Directory.Exists(assetsOut);

        if (needsExtract && Assets is not null)
        {
            Log.Info(LogTag, $"Extracting bundled Game Machine Assets & Mods ({AssetStampVersion}) to {internalRoot} ...");
            ExtractAssetTree(Assets, "Assets", assetsOut);
            ExtractAssetTree(Assets, "Mods", modsOut);
            if (!Directory.Exists(assetsOut) || Directory.GetFiles(assetsOut, "*", SearchOption.AllDirectories).Length == 0)
            {
                Log.Error(LogTag, "Asset extraction produced no files: APK assets/Assets/ folder missing. Fonts, covers and 3D models will not load.");
            }
            else
            {
                File.WriteAllText(stampFile, AssetStampVersion);
                Log.Info(LogTag, $"Asset & Mod extraction completed ({Directory.GetFiles(assetsOut, "*", SearchOption.AllDirectories).Length} asset files).");
            }
        }

        GameMachine.Engine.AssetManager.CustomAssetsRoot = assetsOut;
        ModLoader.CustomModsRoot = modsOut;
        GameSettings.CustomConfigRoot = configOut;
    }

    private static void ExtractAssetTree(global::Android.Content.Res.AssetManager apkAssets, string assetSubPath, string targetDir)
    {
        string[]? entries;
        try
        {
            entries = apkAssets.List(assetSubPath);
        }
        catch
        {
            return;
        }

        if (entries is null || entries.Length == 0)
            return;

        Directory.CreateDirectory(targetDir);
        foreach (string entry in entries)
        {
            string childAssetPath = $"{assetSubPath}/{entry}";
            string childTargetPath = Path.Combine(targetDir, entry);

            string[]? subEntries = null;
            try { subEntries = apkAssets.List(childAssetPath); } catch { }

            if (subEntries is not null && subEntries.Length > 0)
            {
                ExtractAssetTree(apkAssets, childAssetPath, childTargetPath);
            }
            else
            {
                using Stream src = apkAssets.Open(childAssetPath);
                using FileStream dst = File.Create(childTargetPath);
                src.CopyTo(dst);
            }
        }
    }

    private static void RunGameMachine()
    {
        try
        {
            Log.Info(LogTag, "Starting Game Machine v2.2 LauncherApp on Android OpenGL ES 3.0...");
            using var app = new LauncherApp();
            app.Run();
            Log.Info(LogTag, "Game Machine LauncherApp exited gracefully.");
        }
        catch (Exception ex)
        {
            Log.Error(LogTag, $"Unhandled exception in Game Machine main loop: {ex}");
        }
    }
}
