using GameMachine.Launcher;

bool captureScreenshots = args.Any(a => a.Equals("--capture-screenshots", StringComparison.OrdinalIgnoreCase));
string? screenshotDir = null;
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i].Equals("--out-dir", StringComparison.OrdinalIgnoreCase))
        screenshotDir = args[i + 1];
}

using var app = new LauncherApp(captureScreenshots, screenshotDir);
app.Run();
