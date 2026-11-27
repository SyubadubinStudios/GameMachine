# Game Machine — Ultimate Arcade Reborn Collection

> **"100 Arcade Legends. One Machine. Endless Fun."**  
> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> 🌐 **Language / Bahasa:** **English** | [Bahasa Indonesia](README.id.md)

[![Release](https://img.shields.io/github/v/release/SyubadubinStudios/GameMachine?style=flat-square&color=FFB52E)](https://github.com/SyubadubinStudios/GameMachine/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Raylib-cs](https://img.shields.io/badge/Raylib--cs-7.0.2-FF4757?style=flat-square)](https://github.com/ChrisDill/Raylib-cs)
[![Library](https://img.shields.io/badge/Library-100%20Playable%20Games%20%2B%20Mods-2CEAA3?style=flat-square)](#100-playable-arcade-games--modding-sdk)

---

## Download & Install (Zero-Prerequisite Self-Contained Installers)

Grab the ready-to-play installer for your platform from the **[GitHub Releases (v1.0.0)](https://github.com/SyubadubinStudios/GameMachine/releases/tag/v1.0.0)** — `.NET 10` runtime, fonts, shaders, 3D Blender models, 2D art, and bundled Mods are all included!

| Platform | Target RID | Direct Installer Download (`v1.0.0`) | How to Install |
| :--- | :---: | :--- | :--- |
| **Windows 10 / 11 (x64)** | `win-x64` | [GameMachine-v1.0.0-win-x64-installer.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-win-x64-installer.zip) | Extract and double-click **`Install-GameMachine.cmd`** (adds Start Menu & Desktop shortcuts), or run `GameMachine.exe` directly |
| **Linux & Steam Deck** | `linux-x64` | [GameMachine-v1.0.0-linux-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-linux-x64-installer.tar.gz) | `tar -xzf GameMachine-v1.0.0-linux-x64-installer.tar.gz && ./install.sh` (creates XDG menu entry & `gamemachine` CLI) |
| **macOS Apple Silicon (M1–M4)** | `osx-arm64` | [GameMachine-v1.0.0-osx-arm64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-osx-arm64-installer.tar.gz) | Extract & run `./install.sh` to install **`Game Machine.app`** into `~/Applications` |
| **macOS Intel (x64)** | `osx-x64` | [GameMachine-v1.0.0-osx-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-osx-x64-installer.tar.gz) | Extract & run `./install.sh` to install **`Game Machine.app`** into `~/Applications` |
| **Live Services (Windows)** | `win-x64` | [GameMachine-v1.0.0-services-win-x64.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-services-win-x64.zip) | Optional online EF Core + Orleans + SignalR server (`GameMachine.Services.exe`) |
| **Live Services (Linux)** | `linux-x64` | [GameMachine-v1.0.0-services-linux-x64.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-services-linux-x64.tar.gz) | Optional Linux server or use `docker compose up --build` |
| **Checksums** | All | [SHA256SUMS.txt](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/SHA256SUMS.txt) | Verify package integrity with SHA-256 |

---

## Overview

**Game Machine** is a complete, multi-platform modern arcade platform engineered with **.NET 10** and **Raylib-cs**:

- **100 Playable Original Copyright-Safe Arcade Games** across **24 distinct gameplay engines** (**30 Classic**, **15 Beat'em Up**, **15 Fighting**, **15 Run & Gun**, **13 Racing 3D**, **12 Light Gun & Rail 3D** — including **30 True 3D Games**).
- **Midnight Candy Cabinet UI/UX** featuring Live Instant Search (`[/]`), Favorites (`[F]`), **Local Couch Party Gauntlet Mode (`[P]`)**, **6 Unlockable Cabinet Skins & DLC Workshop (`[F3]`)**, **Esports Tournaments & Seasonal Events (`[E]`)**, **Scoped Leaderboards** (`Global · Country · Friends · Seasonal`), and **Live 3D Cabinet Bay**.
- **Community Modding SDK (`Mods/`)**: Zero-recompile JSON cartridge loader with 2 official playable mods (`Syubadubin Hyper Swarm` & `Midnight Autobahn 3D`).
- **8 Blender MCP 3D `.glb` Models + 9 Rodin MCP 2D Artworks + 5 Community GLSL Shader Packs + 3D Three-Point Lighting Shader**.
- **Enterprise Cloud Live Services (`GameMachine.Services`)**: Powered by **Entity Framework Core 10** (PostgreSQL + zero-config SQLite), **Redis Distributed Cache**, **Microsoft Orleans 10 (`MatchmakingGrain`)**, **Real-Time SignalR Client & Server**, **OpenTelemetry Tracing/Metrics**, and **Docker Compose**.
- **Flexible Multi-Platform Input**: **Keyboard & Mouse default**, full **Gamepad** configuration in Options, **Steam Deck Big-Picture auto-detection**, and clickable **Touch / Mobile Overlay**.

---

## Live Screenshots

### 100-Game Midnight Candy Cabinet Hub & Live 3D Cabinet Bay
![Game Machine 100-Game Hub](docs/screenshots/01-hub-launcher.png)

### Cabinet Skins & DLC Workshop · Scoped Leaderboards
| Cabinet Skins & DLC Workshop (`[F3]`) | Scoped Leaderboards (Global / Country / Friends / Seasonal) |
| :---: | :---: |
| ![Skins Store](docs/screenshots/14-skins-dlc-store.png) | ![Scoped Leaderboards](docs/screenshots/15-leaderboards-scoped.png) |

### Esports Tournaments (Blender 3D Trophy) & Community Mods Workshop
| Esports Tournaments & Seasonal Events (`[E]`) | Community Mods Workshop (`Mods/`) |
| :---: | :---: |
| ![Esports Tournaments](docs/screenshots/09-tournaments-3d-trophy.png) | ![Mods Workshop](docs/screenshots/13-mods-workshop.png) |

### Machine Options & Bahasa Indonesia Interface
| Machine Options (KB/Mouse Default + Gamepad + Shader Packs + Handheld) | Bahasa Indonesia Mode |
| :---: | :---: |
| ![Machine Options](docs/screenshots/03-options-controls.png) | ![Indonesian Hub](docs/screenshots/08-hub-indonesian.png) |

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

| Neon Muncher (Classic Maze) | Live 3D Supercar Inspection Bay |
| :---: | :---: |
| ![Neon Muncher](docs/screenshots/04-game-neon-muncher.png) | ![3D Supercar Bay](docs/screenshots/02-hub-3d-showcase.png) |

---

## 100 Playable Arcade Games + Modding SDK

| Category | Count | Gameplay Archetypes & Highlights |
| :--- | :---: | :--- |
| **Classic Arcade** | **30** | Maze Chomp, Vertical Formations, Newtonian Asteroids (2P), Hyperway Hopper, Girder Climber, Orbital Defense, Centipede Swarm, Subterranean Burrower, Isometric Cube Pyramid, Culinary Burger Stacker, Neon Brick Breaker (2P), Bubble Trapper (2P), Cyber Sports Court (2P), Dungeon Bomber (2P) |
| **Beat'em Up** | **15** | 2.5D depth-sorted street, dino-highway, fantasy sword, ninja, harbor, and cyber-hive co-op brawlers (all 1P/2P with custom Bosses) |
| **Fighting** | **15** | 6 Tournament 2D Fighters + 4 Katana/Weapon Duelists + **5 True 3D Blender Arena Fighters** (1P vs AI & 2P Local PvP) |
| **Run & Gun** | **15** | 6 Platform 8-way Commandos + 5 Twin-Stick 360° Arena Shooters + 4 Horizontal Option-Pod Space Shmups (all 1P/2P) |
| **Racing 3D** | **13** | **All True 3D**: 4 Coastal Synthwave Supercars (`supercar_retro.glb`) + 4 GT Circuit Racers (`gt_racer.glb`) + 5 Off-Road 4x4 Rallies (`rally_4x4.glb`) |
| **Light Gun & Rail 3D** | **12** | **All True 3D**: 6 Cover-and-Reload Light Gun Shooters (`mech_drone.glb`) + 6 Supersonic 3D Rail Flight Combat (`starfighter_3d.glb`) |
| **Community Mods** | **2+ ∞** | Dynamically loaded from `Mods/*/mod.json` (`Syubadubin Hyper Swarm`, `Midnight Autobahn 3D`, plus your own mods!) |

---

## Build From Source

```bash
git clone https://github.com/SyubadubinStudios/GameMachine.git
cd GameMachine

# Build & run all Unit + Live Backend Integration Tests (EF Core + Orleans + SignalR + 100 Games)
dotnet build GameMachine.sln -c Release
dotnet test GameMachine.sln -c Release

# Launch Game Machine Desktop/Handheld Client
dotnet run --project src/GameMachine.Launcher -c Release

# Optional: Run Live Services Stack (EF Core + Redis + Orleans + SignalR + OpenTelemetry)
dotnet run --project src/GameMachine.Services -c Release
# Or containerized full stack:
docker compose up --build

# Build all self-contained multi-platform installers locally:
.\scripts\build-installers.ps1 -Version "1.0.0"
```

---

## Documentation

| Topic | English | Bahasa Indonesia |
| :--- | :--- | :--- |
| **Main README & Downloads** | [README.md](README.md) | [README.id.md](README.id.md) |
| **Architecture, Cloud Services & Modding SDK** | [docs/en/architecture.md](docs/en/architecture.md) | [docs/id/arsitektur.md](docs/id/arsitektur.md) |
| **100 Games, Tournaments & Controls Guide** | [docs/en/games-and-controls.md](docs/en/games-and-controls.md) | [docs/id/panduan-game-dan-kontrol.md](docs/id/panduan-game-dan-kontrol.md) |
| **Roadmap & Complete Progress** | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) |

---

## Credits

**Created by Ariana Mischa Fadhila**  
**Syubadubin Studios**  
*Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*
