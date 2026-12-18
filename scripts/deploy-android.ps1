# Deploy & Launch Game Machine Android APK on a connected ADB device
# Created by Ariana Mischa Fadhila — Syubadubin Studios

param(
    [string]$ApkPath = "",
    [string]$SdkRoot = "$env:LOCALAPPDATA\Android\Sdk",
    [switch]$Launch = $true,
    [switch]$CaptureScreenshot = $false,
    [string]$ScreenshotOut = "store\google-play\screenshots\android-device-capture.png"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$adb = Join-Path $SdkRoot "platform-tools\adb.exe"

if (!(Test-Path $adb)) { throw "adb.exe not found at $adb" }

if ([string]::IsNullOrWhiteSpace($ApkPath)) {
    $ApkPath = (Get-ChildItem (Join-Path $repoRoot "release-artifacts") -Filter "GameMachine-*-android-universal.apk" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
}
if ([string]::IsNullOrWhiteSpace($ApkPath) -or !(Test-Path $ApkPath)) {
    throw "APK not found. Run scripts\build-android.ps1 first or pass -ApkPath."
}

Write-Host ">>> Checking connected Android devices..." -ForegroundColor Cyan
$devices = & $adb devices -l
Write-Host $devices
if ($devices -notmatch "\sdevice(\s|$)") {
    throw "No authorized Android device detected over ADB. Please connect via USB with USB Debugging enabled."
}

Write-Host ">>> Installing $ApkPath (adb install -r -g, auto-approving EMUI/Huawei ADB install prompts)..." -ForegroundColor Cyan
$autoApprove = Join-Path $PSScriptRoot "adb-install-autoapprove.py"
if ((Get-Command python -ErrorAction SilentlyContinue) -and (Test-Path $autoApprove)) {
    & python -I $autoApprove $ApkPath $adb
} else {
    Write-Host "    (python not found: tap Continue/Install on the device if it shows an install prompt.)" -ForegroundColor Yellow
    & $adb install -r -g $ApkPath
}
if ($LASTEXITCODE -ne 0) { throw "adb install failed with exit code $LASTEXITCODE" }

if ($Launch) {
    Write-Host ">>> Launching Game Machine on device..." -ForegroundColor Green
    & $adb logcat -c
    & $adb shell am start -n "com.syubadubinstudios.gamemachine/com.syubadubinstudios.gamemachine.MainActivity"
    if ($CaptureScreenshot) {
        Start-Sleep -Seconds 6
        $fullOut = Join-Path $repoRoot $ScreenshotOut
        New-Item -ItemType Directory -Force -Path (Split-Path $fullOut -Parent) | Out-Null
        & $adb shell screencap -p /sdcard/gm_screen.png
        & $adb pull /sdcard/gm_screen.png $fullOut
        & $adb shell rm /sdcard/gm_screen.png
        Write-Host "Saved live device screenshot -> $fullOut" -ForegroundColor Green
    }
}
