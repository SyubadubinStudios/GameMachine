# Multi-Platform Self-Contained Installer Builder for Game Machine
# Builds zero-prerequisite installers for Windows (win-x64), Linux & Steam Deck (linux-x64),
# macOS Apple Silicon (osx-arm64), macOS Intel (osx-x64), and Live Services Backend.
# Created by Ariana Mischa Fadhila — Syubadubin Studios

param(
    [string]$Version = "2.0.0",
    [string]$Configuration = "Release",
    [string]$OutDir = "release-artifacts"
)

$ErrorActionPreference = "Stop"
$root = (Get-Location).Path
$stageRoot = Join-Path $root "dist\self-contained"
$outFull = Join-Path $root $OutDir

if (Test-Path $stageRoot) { Remove-Item $stageRoot -Recurse -Force }
if (Test-Path $outFull) { Remove-Item $outFull -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stageRoot, $outFull | Out-Null

function Publish-Launcher($rid) {
    $dest = Join-Path $stageRoot $rid
    Write-Host ">>> Publishing self-contained Launcher for $rid ..." -ForegroundColor Cyan
    dotnet publish "src/GameMachine.Launcher/GameMachine.Launcher.csproj" `
        -c $Configuration -r $rid --self-contained true `
        -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false `
        -o $dest --nologo | Out-Host
    return $dest
}

# ------------------------------------------------------------------
# 1. WINDOWS (win-x64) INSTALLER PACKAGE (+ Inno Setup if available)
# ------------------------------------------------------------------
$winDir = Publish-Launcher "win-x64"

$winInstallPs1 = @'
param([string]$InstallDir = "$env:LOCALAPPDATA\Programs\SyubadubinStudios\GameMachine")
$ErrorActionPreference = "Stop"
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "Installing Game Machine (by Ariana Mischa Fadhila - Syubadubin Studios) to $InstallDir ..." -ForegroundColor Yellow
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Get-ChildItem $src -Exclude "Install-GameMachine.*","Uninstall-GameMachine.*" | Copy-Item -Destination $InstallDir -Recurse -Force
Copy-Item (Join-Path $src "Uninstall-GameMachine.ps1") $InstallDir -Force

$wsh = New-Object -ComObject WScript.Shell
$startMenu = Join-Path ([Environment]::GetFolderPath("Programs")) "Game Machine"
New-Item -ItemType Directory -Force -Path $startMenu | Out-Null

$sc1 = $wsh.CreateShortcut((Join-Path $startMenu "Game Machine.lnk"))
$sc1.TargetPath = Join-Path $InstallDir "GameMachine.exe"
$sc1.WorkingDirectory = $InstallDir
$sc1.IconLocation = (Join-Path $InstallDir "GameMachine.exe") + ",0"
$sc1.Description = "Game Machine - Ultimate Arcade Reborn Collection (Syubadubin Studios)"
$sc1.Save()

$sc2 = $wsh.CreateShortcut((Join-Path ([Environment]::GetFolderPath("Desktop")) "Game Machine.lnk"))
$sc2.TargetPath = Join-Path $InstallDir "GameMachine.exe"
$sc2.WorkingDirectory = $InstallDir
$sc2.IconLocation = (Join-Path $InstallDir "GameMachine.exe") + ",0"
$sc2.Description = "Game Machine - Ultimate Arcade Reborn Collection"
$sc2.Save()

Write-Host "Installed! Shortcuts added to Start Menu and Desktop." -ForegroundColor Green
Start-Process (Join-Path $InstallDir "GameMachine.exe") -WorkingDirectory $InstallDir
'@

$winUninstallPs1 = @'
$InstallDir = "$env:LOCALAPPDATA\Programs\SyubadubinStudios\GameMachine"
Remove-Item (Join-Path ([Environment]::GetFolderPath("Desktop")) "Game Machine.lnk") -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath("Programs")) "Game Machine") -Recurse -Force -ErrorAction SilentlyContinue
if (Test-Path $InstallDir) { Remove-Item $InstallDir -Recurse -Force }
Write-Host "Game Machine uninstalled cleanly." -ForegroundColor Yellow
'@

$winCmd = "@echo off`r`npowershell -ExecutionPolicy Bypass -File `"%~dp0Install-GameMachine.ps1`"`r`npause`r`n"

Set-Content (Join-Path $winDir "Install-GameMachine.ps1") $winInstallPs1 -Encoding UTF8
Set-Content (Join-Path $winDir "Uninstall-GameMachine.ps1") $winUninstallPs1 -Encoding UTF8
Set-Content (Join-Path $winDir "Install-GameMachine.cmd") $winCmd -Encoding ASCII

$winZip = Join-Path $outFull "GameMachine-v$Version-win-x64-installer.zip"
Compress-Archive -Path "$winDir\*" -DestinationPath $winZip -Force

$iscc = @("C:\Program Files (x86)\Inno Setup 6\ISCC.exe", "C:\Program Files\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    Write-Host ">>> Building Windows Inno Setup EXE ..." -ForegroundColor Cyan
    & $iscc (Join-Path $root "installer\GameMachine.iss")
}

# ------------------------------------------------------------------
# 2. LINUX & STEAM DECK (linux-x64) INSTALLER TAR.GZ
# ------------------------------------------------------------------
$linDir = Publish-Launcher "linux-x64"

$linInstall = @'
#!/usr/bin/env bash
set -euo pipefail
SRC_DIR="$(cd "$(dirname "$0")" && pwd)"
APP_DIR="${HOME}/.local/share/GameMachine"
BIN_DIR="${HOME}/.local/bin"
DESKTOP_DIR="${HOME}/.local/share/applications"

echo "Installing Game Machine (Ariana Mischa Fadhila - Syubadubin Studios) -> ${APP_DIR}"
mkdir -p "${APP_DIR}" "${BIN_DIR}" "${DESKTOP_DIR}"
cp -rf "${SRC_DIR}/." "${APP_DIR}/"
chmod +x "${APP_DIR}/GameMachine" "${APP_DIR}/install.sh" "${APP_DIR}/uninstall.sh"
ln -sf "${APP_DIR}/GameMachine" "${BIN_DIR}/gamemachine"

cat > "${DESKTOP_DIR}/gamemachine.desktop" <<EOF
[Desktop Entry]
Name=Game Machine
Comment=Ultimate Arcade Reborn Collection — Syubadubin Studios
Exec=${APP_DIR}/GameMachine
Path=${APP_DIR}
Icon=${APP_DIR}/Assets/Sprites/Art/app_icon.png
Terminal=false
Type=Application
Categories=Game;ArcadeGame;
EOF

echo "Installed! Run 'gamemachine' or open 'Game Machine' from your Applications / Steam Deck menu."
'@

$linUninstall = @'
#!/usr/bin/env bash
rm -rf "${HOME}/.local/share/GameMachine" "${HOME}/.local/bin/gamemachine" "${HOME}/.local/share/applications/gamemachine.desktop"
echo "Game Machine uninstalled cleanly."
'@

[System.IO.File]::WriteAllText((Join-Path $linDir "install.sh"), ($linInstall -replace "`r`n","`n"))
[System.IO.File]::WriteAllText((Join-Path $linDir "uninstall.sh"), ($linUninstall -replace "`r`n","`n"))

$linTar = Join-Path $outFull "GameMachine-v$Version-linux-x64-installer.tar.gz"
tar -czf $linTar -C $linDir .

# ------------------------------------------------------------------
# 3 & 4. macOS APPLE SILICON (osx-arm64) & INTEL (osx-x64) .app BUNDLE
# ------------------------------------------------------------------
foreach ($macRid in @("osx-arm64", "osx-x64")) {
    $rawDir = Publish-Launcher $macRid
    $bundleRoot = Join-Path $stageRoot "$macRid-bundle"
    $appMacOs = Join-Path $bundleRoot "Game Machine.app\Contents\MacOS"
    $appRes = Join-Path $bundleRoot "Game Machine.app\Contents\Resources"
    New-Item -ItemType Directory -Force -Path $appMacOs, $appRes | Out-Null
    Copy-Item "$rawDir\*" $appMacOs -Recurse -Force
    $iconPng = Join-Path $root "Assets\Sprites\Art\app_icon.png"
    if (Test-Path $iconPng) { Copy-Item $iconPng (Join-Path $appRes "app_icon.png") -Force }

    $plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>Game Machine</string>
    <key>CFBundleDisplayName</key><string>Game Machine</string>
    <key>CFBundleIdentifier</key><string>com.syubadubinstudios.gamemachine</string>
    <key>CFBundleVersion</key><string>$Version</string>
    <key>CFBundleShortVersionString</key><string>$Version</string>
    <key>CFBundleExecutable</key><string>GameMachine</string>
    <key>CFBundleIconFile</key><string>app_icon.png</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
"@
    [System.IO.File]::WriteAllText((Join-Path $bundleRoot "Game Machine.app\Contents\Info.plist"), ($plist -replace "`r`n","`n"))

    $macInstall = @'
#!/usr/bin/env bash
set -euo pipefail
SRC_DIR="$(cd "$(dirname "$0")" && pwd)"
TARGET_DIR="${HOME}/Applications"
mkdir -p "${TARGET_DIR}"
rm -rf "${TARGET_DIR}/Game Machine.app"
cp -R "${SRC_DIR}/Game Machine.app" "${TARGET_DIR}/"
chmod +x "${TARGET_DIR}/Game Machine.app/Contents/MacOS/GameMachine"
xattr -dr com.apple.quarantine "${TARGET_DIR}/Game Machine.app" 2>/dev/null || true
echo "Installed Game Machine.app to ${TARGET_DIR}!"
open "${TARGET_DIR}/Game Machine.app"
'@
    [System.IO.File]::WriteAllText((Join-Path $bundleRoot "install.sh"), ($macInstall -replace "`r`n","`n"))

    $macTar = Join-Path $outFull "GameMachine-v$Version-$macRid-installer.tar.gz"
    tar -czf $macTar -C $bundleRoot .
}

# ------------------------------------------------------------------
# 5. LIVE SERVICES BACKEND PACKAGES (win-x64 & linux-x64)
# ------------------------------------------------------------------
foreach ($svcRid in @("win-x64", "linux-x64")) {
    $svcDest = Join-Path $stageRoot "services-$svcRid"
    Write-Host ">>> Publishing Live Services for $svcRid ..." -ForegroundColor Cyan
    dotnet publish "src/GameMachine.Services/GameMachine.Services.csproj" `
        -c $Configuration -r $svcRid --self-contained false `
        -p:DebugType=None -p:DebugSymbols=false -o $svcDest --nologo | Out-Host
    if ($svcRid -eq "win-x64") {
        Compress-Archive -Path "$svcDest\*" -DestinationPath (Join-Path $outFull "GameMachine-v$Version-services-win-x64.zip") -Force
    } else {
        tar -czf (Join-Path $outFull "GameMachine-v$Version-services-linux-x64.tar.gz") -C $svcDest .
    }
}

# ------------------------------------------------------------------
# 6. SHA256 CHECKSUMS
# ------------------------------------------------------------------
$hashes = Get-ChildItem $outFull -File | Sort-Object Name | ForEach-Object {
    $h = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$h  $($_.Name)"
}
Set-Content (Join-Path $outFull "SHA256SUMS.txt") $hashes -Encoding ASCII

Write-Host "`nAll installers ready in $outFull :" -ForegroundColor Green
Get-ChildItem $outFull | Select-Object Name, @{N='SizeMB';E={[math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize
