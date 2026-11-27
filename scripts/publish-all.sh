#!/usr/bin/env bash
# Multi-Platform Release Publisher for Game Machine (Windows / Linux & Steam Deck / macOS)
# Created by Ariana Mischa Fadhila — Syubadubin Studios
set -euo pipefail

CONFIG="${1:-Release}"
OUT_ROOT="${2:-dist}"

for RID in win-x64 linux-x64 osx-arm64 osx-x64; do
  DEST="$OUT_ROOT/GameMachine-$RID"
  echo "Publishing Game Machine for $RID -> $DEST ..."
  dotnet publish src/GameMachine.Launcher/GameMachine.Launcher.csproj \
    -c "$CONFIG" -r "$RID" --self-contained false -o "$DEST"
done

echo "Publishing Game Machine Live Services ..."
dotnet publish src/GameMachine.Services/GameMachine.Services.csproj \
  -c "$CONFIG" -o "$OUT_ROOT/GameMachine-Services"

echo "All platform packages published cleanly to $OUT_ROOT!"
