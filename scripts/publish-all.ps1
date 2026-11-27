# Multi-Platform Release Publisher for Game Machine (Windows / Linux & Steam Deck / macOS)
# Created by Ariana Mischa Fadhila — Syubadubin Studios
param(
    [string]$Configuration = "Release",
    [string]$OutRoot = "dist"
)

$ErrorActionPreference = "Stop"
$rids = @("win-x64", "linux-x64", "osx-arm64", "osx-x64")

foreach ($rid in $rids) {
    $dest = Join-Path $OutRoot "GameMachine-$rid"
    Write-Host "Publishing Game Machine for $rid -> $dest ..." -ForegroundColor Cyan
    dotnet publish src/GameMachine.Launcher/GameMachine.Launcher.csproj `
        -c $Configuration -r $rid --self-contained false -o $dest
}

Write-Host "Publishing Game Machine Live Services ..." -ForegroundColor Cyan
dotnet publish src/GameMachine.Services/GameMachine.Services.csproj `
    -c $Configuration -o (Join-Path $OutRoot "GameMachine-Services")

Write-Host "All platform packages published cleanly to $OutRoot!" -ForegroundColor Green
