# Game Machine — Ultimate Arcade Reborn Collection

> **"100 Arcade Legends. One Machine. Endless Fun."**  
> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> 🌐 **Language / Bahasa:** **English** | [Bahasa Indonesia](README.id.md)

[![Release](https://img.shields.io/github/v/release/SyubadubinStudios/GameMachine?style=flat-square&color=FFB52E)](https://github.com/SyubadubinStudios/GameMachine/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Raylib-cs](https://img.shields.io/badge/Raylib--cs-7.0.2-FF4757?style=flat-square)](https://github.com/ChrisDill/Raylib-cs)
[![Library](https://img.shields.io/badge/Library-105%20Playable%20Games-2CEAA3?style=flat-square)](#100-playable-arcade-games--5-official-mods)
[![Netplay](https://img.shields.io/badge/Netplay-GGPO%20Rollback%20120Hz-00E5FF?style=flat-square)](#online-rollback-netplay-v20)

---

## Download & Install (Zero-Prerequisite Multi-Platform Installers — `v2.2.0`)

Grab the ready-to-play installer for your platform from **[GitHub Releases (`v2.2.0`)](https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.2.0)** — `.NET 10` runtime, fonts, GLSL 330 + OpenGL ES 3.0 shaders, **12 Blender 3D models**, **19 remade HD transparent 2D sprites**, **12 `sprite-gen` multi-frame keyframe animation sheets**, **15 bespoke 2D cover artworks**, official App Icon, and **5 bundled official Mods (105 total playable games)** are all included!

| Platform | Target RID / ABI | Direct Installer Download (`v2.2.0`) | How to Install |
| :--- | :---: | :--- | :--- |
| **Android 7.0–16 (APK)** | `arm64-v8a` / `armeabi-v7a` / `x86_64` | [GameMachine-v2.2.0-android-universal.apk](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-android-universal.apk) | Signed 16 KB page-aligned universal APK (`scripts/build-android.ps1` / `scripts/deploy-android.ps1`) |
| **Google Play Store (AAB)** | Universal Bundle | `release-artifacts/GameMachine-v2.2.0-android-playstore.aab` | Signed Android App Bundle + complete Play Console submission kit in [`store/google-play/`](store/google-play/README.md) |
| **Windows 10 / 11 (x64)** | `win-x64` | [GameMachine-v2.2.0-win-x64-installer.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-win-x64-installer.zip) | Extract and double-click **`Install-GameMachine.cmd`** (adds Start Menu & Desktop shortcuts with official icon), or run `GameMachine.exe` directly |
| **Linux & Steam Deck** | `linux-x64` | [GameMachine-v2.2.0-linux-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-linux-x64-installer.tar.gz) | `tar -xzf GameMachine-v2.2.0-linux-x64-installer.tar.gz && ./install.sh` (creates XDG desktop entry with icon & `gamemachine` CLI) |
| **macOS Apple Silicon (M1–M4)** | `osx-arm64` | [GameMachine-v2.2.0-osx-arm64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-osx-arm64-installer.tar.gz) | Extract & run `./install.sh` to install **`Game Machine.app`** into `~/Applications` |
| **macOS Intel (x64)** | `osx-x64` | [GameMachine-v2.2.0-osx-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-osx-x64-installer.tar.gz) | Extract & run `./install.sh` to install **`Game Machine.app`** into `~/Applications` |
| **Live Services (Windows)** | `win-x64` | [GameMachine-v2.2.0-services-win-x64.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-services-win-x64.zip) | Optional online EF Core + Orleans + SignalR Rollback Relay server (`GameMachine.Services.exe`) |
| **Live Services (Linux)** | `linux-x64` | [GameMachine-v2.2.0-services-linux-x64.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-services-linux-x64.tar.gz) | Optional Linux server or use `docker compose up --build` |
| **Checksums** | All | [SHA256SUMS.txt](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/SHA256SUMS.txt) | Verify package integrity with SHA-256 |

---

## What's New in `v2.2.0`

- **Official Android Release + Google Play Store Publishing Kit (`com.syubadubinstudios.gamemachine`)**: Full `.NET 10` Android `NativeActivity` host (`src/GameMachine.Android`) powered by custom-compiled **Raylib 5.5 OpenGL ES 3.0** libraries (`arm64-v8a`, `armeabi-v7a`, `x86_64`) with **16 KB ELF page alignment**, **Multi-Touch Virtual Arcade Controller** (analog stick + `ATK`/`JUMP`/`DASH`/`ULT` + `|| PAUSE` + direct tap Light Gun aiming + swipe scrolling), signed Universal APK & Google Play AAB (`scripts/build-android.ps1`), and complete Play Store graphics, EN/ID listings, Data Safety/IARC forms, 20 Phone/Tablet screenshots, and bilingual legal/landing HTML pages in [`store/google-play/`](store/google-play/README.md).
- **`sprite-gen` Multi-Frame Keyframe Sprite Animations**: Generated **12 foot-aligned multi-row keyframe sheets** (`Assets/Sprites/Sheets/sheets_manifest.json`) combining Rodin GPT Image Flare 4-frame action strips (`sprite-gen slice-sheet`) with `sprite-gen breathe --mode smooth` idle breathing loops across brawler, katana samurai, commando, chef, bomber hero, troopers, thugs, and bosses.
- **Remade HD Transparent Classic Sprites & App Icon**: Remade 7 classic arcade sprites via Rodin GPT Image Flare (`spr_chomper_open`, `spr_chomper_closed`, `spr_cyber_ghost`, `spr_starfighter`, `spr_alien_drone`, `spr_cyber_frog`, `spr_hover_car`, plus upgraded `spr_cyber_athlete` & new adaptive-ready golden cabinet App Icon).

- **HD 2D Character, Enemy & Boss Sprite Overhaul (`v2.1.0`)**: Replaced all basic geometric characters/enemies across all **17 2D engines (70+ games)** with **12 cel-shaded transparent HD sprites** (Trilinear-mipmapped) + **`SpriteRenderer2D`** procedural animation (walk bounce, jump elevation, attack lunge + crescent energy arcs, guard shields, stun stars, and upgraded starfighters, scalloped cyber-ghosts, articulated cyber-frogs & centipedes).

- **Online Rollback Netplay (`[N]`)**: GGPO-style deterministic **120Hz Input-Delay + Rollback Netcode** (`12-byte NetInputPacket`, pre-allocated `128-frame` zero-alloc ring buffers, input prediction, misprediction detection & deterministic replay), real-time **SignalR `ArcadeHub` frame relay & RTT sync ping**, dedicated **Online Rollback Netplay Lobby**, and live **Rollback HUD telemetry pill** (`ROOM · PING · DELAY · RB · FRAME`).
- **About & Cinematic Scrolling Credits (`[C]` / `ABOUT`)**: Parallax deep-space starfield, smooth auto-scrolling credits reel with interactive Fast-Forward (`3.2×`), Rewind, Pause & Restart controls, paired with a live spinning **Blender 3D Syubadubin Golden Coin Emblem**.
- **12 Bespoke Blender 3D Models (`.glb`)**: Added **`cyber_samurai.glb`** (live playable 3D fighter in *Cyber Dojo 3D* & *Apex Champion 3D*), **`boss_dreadnought.glb`**, **`mecha_rex.glb`**, and **`arcade_coin_emblem.glb`**.
- **15 Bespoke 2D Artworks + Official App Icon**: Added flagship cover art (`art_neon_muncher`, `art_canyon_rally`, `art_afterburn_strike`, `art_prism_pyramid`, `art_dino_strikers`) plus official **`app_icon.ico`** / **`app_icon.png`** embedded across Windows EXE, runtime window icon, Linux `.desktop`, and macOS `.app`.
- **5 Official Community Mods (`105` Total Playable Games)**: Expanded `Mods/` to cover all 5 Modding SDK templates (`twinstick`, `racer3d`, `brick`, `shmup`, `lightgun3d`) with `ModLoader.ValidateManifest`.

---

## Live Screenshots

### 105-Game Midnight Candy Cabinet Hub & Live 3D Cabinet Bay
![Game Machine 105-Game Hub](docs/screenshots/01-hub-launcher.png)

### Online Rollback Netplay Lobby (`[N]`) · Live 3D Cyber Samurai Rollback Combat
| Online Rollback Netplay Lobby (`[N]`) | Cyber Dojo 3D (`cyber_samurai.glb`) + Live Rollback HUD |
| :---: | :---: |
| ![Rollback Netplay Lobby](docs/screenshots/16-netplay-rollback-lobby.png) | ![Cyber Dojo 3D Netplay](docs/screenshots/17-game-cyber-dojo-3d-netplay.png) |

### About & Cinematic Scrolling Credits (`[C]`) · Community Mods Workshop (5 Official Mods)
| About & Cinematic Scrolling Credits (`arcade_coin_emblem.glb`) | Community Mods Workshop (`5 Official Mods`) |
| :---: | :---: |
| ![About & Scrolling Credits](docs/screenshots/18-about-scrolling-credits.png) | ![Mods Workshop](docs/screenshots/13-mods-workshop.png) |

### Cabinet Skins & DLC Workshop · Scoped Leaderboards
| Cabinet Skins & DLC Workshop (`[F3]`) | Scoped Leaderboards (Global / Country / Friends / Seasonal) |
| :---: | :---: |
| ![Skins Store](docs/screenshots/14-skins-dlc-store.png) | ![Scoped Leaderboards](docs/screenshots/15-leaderboards-scoped.png) |

### Esports Tournaments (Blender 3D Trophy) · Machine Options · Bahasa Indonesia
| Esports Tournaments & Seasonal Events (`[E]`) | Machine Options (KB/Mouse Default + Gamepad + 5 Shaders) |
| :---: | :---: |
| ![Esports Tournaments](docs/screenshots/09-tournaments-3d-trophy.png) | ![Machine Options](docs/screenshots/03-options-controls.png) |

### True 3D Blender & Classic Gameplay Captures
| Sunset Horizon 3D (`supercar_retro.glb`) | Canyon Rally 3D (`rally_4x4.glb`) |
| :---: | :---: |
| ![Sunset Horizon 3D](docs/screenshots/05-game-sunset-horizon-3d.png) | ![Canyon Rally 3D](docs/screenshots/10-game-canyon-rally-3d.png) |

| Afterburn Strike 3D (`starfighter_3d.glb`) | Poly Fighters 3D (`fighter_cyber.glb`) |
| :---: | :---: |
| ![Afterburn Strike 3D](docs/screenshots/11-game-afterburn-strike-3d.png) | ![Poly Fighters 3D](docs/screenshots/06-game-poly-fighters-3d.png) |

| Crisis Protocol 3D (`mech_drone.glb`) | Prism Pyramid (Isometric Reborn) |
| :---: | :---: |
| ![Crisis Protocol 3D](docs/screenshots/07-game-crisis-protocol-3d.png) | ![Prism Pyramid](docs/screenshots/12-game-prism-pyramid.png) |

| Neon Muncher (Metallic Chomper & Scalloped Cyber-Ghosts) | Bahasa Indonesia Mode (`[F2]`) |
| :---: | :---: |
| ![Neon Muncher](docs/screenshots/04-game-neon-muncher.png) | ![Indonesian Hub](docs/screenshots/08-hub-indonesian.png) |

### Upgraded HD 2D Character & Enemy Sprites (`SpriteRenderer2D` + 12 Transparent HD Sprites)
| Metro Brawlers (Street Brawler vs Cyberpunk Thugs) | Ronin Clash (Cyber Ronin Katana 1v1 Duel) |
| :---: | :---: |
| ![Metro Brawlers HD 2D](docs/screenshots/19-game-metro-brawlers-hd2d.png) | ![Ronin Clash HD 2D](docs/screenshots/20-game-ronin-clash-hd2d.png) |

| Chrome Commando (Tactical Commando vs Cyber Troopers) | Bistro Blitz (Master Chef vs Fiery Chili Food-Bots) |
| :---: | :---: |
| ![Chrome Commando HD 2D](docs/screenshots/21-game-chrome-commando-hd2d.png) | ![Bistro Blitz HD 2D](docs/screenshots/22-game-bistro-blitz-hd2d.png) |

### Android Multi-Touch Overlay & Remade Classic HD Sprites (`v2.2.0`)
| Android Multi-Touch Arcade Pad (Metro Brawlers) | Android Multi-Touch True 3D (Sunset Horizon 3D) |
| :---: | :---: |
| ![Android Touch Metro Brawlers](docs/screenshots/25-android-touch-metro-brawlers.png) | ![Android Touch Sunset Horizon 3D](docs/screenshots/26-android-touch-sunset-horizon-3d.png) |

| Star Vanguard (Remade HD Starfighter & Alien Drones) | Skyline Crossing (Remade HD Cyber-Frog & Hover Cars) |
| :---: | :---: |
| ![Star Vanguard HD](docs/screenshots/23-game-star-vanguard-hd.png) | ![Skyline Crossing HD](docs/screenshots/24-game-skyline-crossing-hd.png) |

---

## 100 Playable Arcade Games + 5 Official Mods

| Category | Count | Gameplay Archetypes & Highlights |
| :--- | :---: | :--- |
| **Classic Arcade** | **30** | Maze Chomp, Vertical Formations, Newtonian Asteroids (2P), Hyperway Hopper, Girder Climber, Orbital Defense, Centipede Swarm, Subterranean Burrower, Isometric Cube Pyramid, Culinary Burger Stacker, Neon Brick Breaker (2P), Bubble Trapper (2P), Cyber Sports Court (2P), Dungeon Bomber (2P) |
| **Beat'em Up** | **15** | 2.5D depth-sorted street, dino-highway (`mecha_rex.glb`), fantasy sword, ninja, harbor, and cyber-hive co-op brawlers (all 1P/2P with custom Bosses) |
| **Fighting** | **15** | 6 Tournament 2D Fighters + 4 Katana/Weapon Duelists + **5 True 3D Blender Arena Fighters** (`fighter_cyber.glb` & `cyber_samurai.glb`, 1P/2P + Online Rollback Netplay) |
| **Run & Gun** | **15** | 6 Platform 8-way Commandos (`boss_dreadnought.glb`) + 5 Twin-Stick 360° Arena Shooters + 4 Horizontal Option-Pod Space Shmups (all 1P/2P) |
| **Racing 3D** | **13** | **All True 3D**: 4 Coastal Synthwave Supercars (`supercar_retro.glb`) + 4 GT Circuit Racers (`gt_racer.glb`) + 5 Off-Road 4x4 Rallies (`rally_4x4.glb`) |
| **Light Gun & Rail 3D** | **12** | **All True 3D**: 6 Cover-and-Reload Light Gun Shooters (`mech_drone.glb`) + 6 Supersonic 3D Rail Flight Combat (`starfighter_3d.glb`) |
| **Official Community Mods** | **5+ ∞** | Dynamically loaded & validated from `Mods/*/mod.json`: `Cyber Brick Fever`, `Graviton Zenith DX`, `Midnight Autobahn 3D`, `Neon Precinct Zero 3D`, `Syubadubin Hyper Swarm` |

---

## Build From Source

```bash
git clone https://github.com/SyubadubinStudios/GameMachine.git
cd GameMachine

# Build & run all 10 Unit + Live Backend Integration Tests (Rollback Netcode + SignalR Relay + EF Core + Orleans + 105 Games)
dotnet build GameMachine.sln -c Release
dotnet test GameMachine.sln -c Release

# Launch Game Machine Desktop/Handheld Client
dotnet run --project src/GameMachine.Launcher -c Release

# Optional: Run Live Services Stack (EF Core + Redis + Orleans + SignalR Rollback Hub + OpenTelemetry)
dotnet run --project src/GameMachine.Services -c Release
# Or containerized full stack:
docker compose up --build

# Build all self-contained multi-platform installers locally:
.\scripts\build-installers.ps1 -Version "2.1.0"
```

---

## Documentation

| Topic | English | Bahasa Indonesia |
| :--- | :--- | :--- |
| **Main README & Downloads** | [README.md](README.md) | [README.id.md](README.id.md) |
| **Architecture, Rollback Netplay & Modding SDK** | [docs/en/architecture.md](docs/en/architecture.md) | [docs/id/arsitektur.md](docs/id/arsitektur.md) |
| **105 Games, Netplay, Tournaments & Controls Guide** | [docs/en/games-and-controls.md](docs/en/games-and-controls.md) | [docs/id/panduan-game-dan-kontrol.md](docs/id/panduan-game-dan-kontrol.md) |
| **Social Media Marketing & Press Kit** | [docs/marketing/README.md](docs/marketing/README.md) · [EN Copy](docs/marketing/social-media-copy-en.md) | [docs/marketing/README.md](docs/marketing/README.md) · [Konten ID](docs/marketing/social-media-copy-id.md) |
| **Roadmap & Complete Progress** | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) |

---

## Credits

**Created by Ariana Mischa Fadhila**  
**Syubadubin Studios**  
*Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*
