# Game Machine v2.0.0 — Rollback Netplay, 3D/2D Showcase & Scrolling Credits Edition

> **"100 Arcade Legends. One Machine. Endless Fun."**  
> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> *Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*

---

## Highlights in `v2.0.0`

### 1. GGPO-Style 120Hz Online Rollback Netplay (`[N]`)
- **Zero-Allocation Deterministic Rollback Engine** (`RollbackNetcodeSession`): 12-byte quantized `NetInputPacket`, pre-allocated 128-frame ring buffers, configurable `0–4f` input delay, input prediction, misprediction detection, and deterministic frame replay (`ConsumeRollback`).
- **Real-Time SignalR Frame Relay**: `ArcadeHub.SendInputFrame` and `ArcadeHub.RequestSyncPing` broadcast frame inputs & measure live RTT ping across Orleans matchmaking rooms.
- **Online Rollback Netplay Lobby & Live HUD Telemetry**: Select from 6 featured 2P Rollback arenas (with live Blender 3D preview), tune input delay & Live/Loopback mode, and monitor real-time `ROOM · PING · DELAY · RB · FRAME` inside gameplay.

### 2. About & Cinematic Scrolling Credits Theater (`[C]` / `ABOUT`)
- Split-screen **About Studio** panel featuring a live spinning **Blender 3D Syubadubin Golden Coin Emblem** (`arcade_coin_emblem.glb`), version & architecture tiles, and creator spotlight.
- Animated deep-space **parallax starfield + smooth scissored scrolling credits reel** with interactive `[SPACE/DOWN]` 3.2× Fast-Forward, `[UP]` Rewind, `[P]` Pause, and `[R]` Restart controls.

### 3. 12 Bespoke Blender 3D Models + 15 Bespoke 2D Artworks + Official App Icon
- **4 New Blender 3D Models** (12 total): `cyber_samurai.glb` (playable in *Cyber Dojo 3D* & *Apex Champion 3D*), `boss_dreadnought.glb`, `mecha_rex.glb`, and `arcade_coin_emblem.glb`.
- **5 New Flagship 2D Cover Artworks** (15 total): `art_neon_muncher`, `art_canyon_rally`, `art_afterburn_strike`, `art_prism_pyramid`, `art_dino_strikers`.
- **Official Cabinet App Icon**: `app_icon.ico` embedded into Windows `GameMachine.exe` & shortcuts, runtime `Raylib.SetWindowIcon`, Linux `.desktop` icon, and macOS `.app` bundle icon.

### 4. Expanded Community Modding Ecosystem (5 Official Mods — 105 Playable Games)
- Added 3 new official mods (`Cyber Brick Fever`, `Graviton Zenith DX`, `Neon Precinct Zero 3D`) alongside `Syubadubin Hyper Swarm` and `Midnight Autobahn 3D`, covering all 5 Modding SDK templates with `ModLoader.ValidateManifest`.

---

## Multi-Platform Self-Contained Installers (Zero Prerequisites)

| Platform | File | Quick Install |
| :--- | :--- | :--- |
| **Windows 10/11 (x64)** | `GameMachine-v2.0.0-win-x64-installer.zip` | Extract & run `Install-GameMachine.cmd` (or `GameMachine.exe` directly) |
| **Linux & Steam Deck (x64)** | `GameMachine-v2.0.0-linux-x64-installer.tar.gz` | `tar -xzf ... && ./install.sh` |
| **macOS Apple Silicon (arm64)** | `GameMachine-v2.0.0-osx-arm64-installer.tar.gz` | Extract & run `./install.sh` (`~/Applications/Game Machine.app`) |
| **macOS Intel (x64)** | `GameMachine-v2.0.0-osx-x64-installer.tar.gz` | Extract & run `./install.sh` (`~/Applications/Game Machine.app`) |
| **Live Services Backend (Win)** | `GameMachine-v2.0.0-services-win-x64.zip` | Optional EF Core + Redis + Orleans + SignalR Rollback Relay server |
| **Live Services Backend (Linux)** | `GameMachine-v2.0.0-services-linux-x64.tar.gz` | Optional Linux server (or `docker compose up --build`) |
| **Checksums** | `SHA256SUMS.txt` | Verify SHA-256 package hashes |

---

## Verification Summary
- Build: `0 Warnings, 0 Errors` (`.NET 10.0`, `Release`).
- Automated Tests: `10/10 Passed` (including GGPO Rollback unit tests, live two-peer SignalR `SendInputFrame` / `RequestSyncPing` relay integration tests, EF Core, Microsoft Orleans 10, 5-Mod validator, and deterministic simulation of all 105 playable games).
