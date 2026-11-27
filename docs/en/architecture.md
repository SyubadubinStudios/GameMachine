# Technical Architecture, Live Services & Modding SDK Guide

> **Game Machine — Release v2.0.0 (100 Games + 5 Mods + GGPO Rollback Netplay + 12 Blender 3D Models)**  
> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> 🌐 **English** | [Bahasa Indonesia](../id/arsitektur.md)

---

## 1. Multi-Project `.NET 10` Architecture

```text
+-------------------------------------------------------------------------+
|  GameMachine.Launcher  (100-Game Candy Hub, 3D Bay, Tournaments, Mods)  |
+-------------------------------------------------------------------------+
                   |                                     |
                   v                                     v
+--------------------------------------+  +-------------------------------+
|  GameMachine.Games                   |  |  GameMachine.Services         |
|  24 Distinct Engines -> 100 Titles   |  |  ASP.NET Core + SignalR Hub   |
|  + Dynamic Community Mod Cartridges  |  |  Matchmaking + Metrics + YAML |
+--------------------------------------+  +-------------------------------+
                   |
                   v
+-------------------------------------------------------------------------+
|  GameMachine.Runtime   (GameContext, ProfileStore, TournamentManager,   |
|                         LiveServiceClient, ModLoader, GameHudRenderer)  |
+-------------------------------------------------------------------------+
                   |
                   v
+-------------------------------------------------------------------------+
|  GameMachine.Engine    (Pooled VFX, 5 Shader Packs, Lit3D Shader,       |
|                         Synth Audio, InputManager, Handheld/Touch UI)   |
+-------------------------------------------------------------------------+
```

---

## 2. Performance & Memory Engineering

- **Fixed-Timestep 120 Hz Simulation** (`1/120s` step clamped cleanly against spiral-of-death) for consistent gameplay across 60/120/144 Hz screens.
- **Zero-Allocation Hot-Loop Pooling**: `ParticleSystem` (`Particle[2048]`, `Shockwave[64]`, `LightningBolt[32]`, `FloatingPopup[64]`) and every game engine use fixed value-type `struct[]` pools and `stackalloc` buffers.
- **5 Community Shader Packs (`Assets/Shaders/postprocess.fs`)**: `Candy HDR Bloom`, `Arcade CRT Phosphor`, `Neon Synthwave`, `Emerald Matrix`, and `Pocket Amber CRT`.
- **Three-Point 3D Lighting Shader (`Assets/Shaders/lit3d.vs` & `lit3d.fs`)**: Applied automatically to all **12 Blender MCP `.glb` models** (`arcade_cabinet`, `supercar_retro`, `gt_racer`, `fighter_cyber`, `mech_drone`, `rally_4x4`, `starfighter_3d`, `trophy_cup`, `cyber_samurai`, `boss_dreadnought`, `mecha_rex`, `arcade_coin_emblem`).
- **15 Rodin MCP (GPT Image Flare) Artworks + Official App Icon**: `hub_hero`, 6 category banners, `cat_tournaments`, `cat_mods`, 5 bespoke flagship covers (`art_neon_muncher`, `art_canyon_rally`, `art_afterburn_strike`, `art_prism_pyramid`, `art_dino_strikers`), plus `app_icon.png` / `Assets/app_icon.ico`.
- **GGPO-Style 120Hz Rollback Netcode (`GameMachine.Engine/RollbackNetcode.cs`)**: Uses compact 12-byte quantized `NetInputPacket` structs, pre-allocated 128-frame ring buffers, configurable input delay (`0–4f`), input prediction, misprediction detection, deterministic replay hooks (`ConsumeRollback`), and SignalR `SendInputFrame` / `RequestSyncPing` frame relay.

---

## 3. Community Modding SDK (`Mods/`)

Drop any folder containing a `mod.json` into `Mods/` and restart Game Machine — it automatically appears under the **`MODS`** tab and is immediately playable!

```json
{
  "id": "my-custom-arcade",
  "title": "Neon Hyper Blitz",
  "author": "Your Name",
  "version": "1.0.0",
  "subtitleEn": "Custom 360° Arena Cartridge",
  "subtitleId": "Kartrid Arena Kustom 360°",
  "descriptionEn": "High-speed custom arcade cartridge.",
  "descriptionId": "Kartrid arcade kustom berkecepatan tinggi.",
  "baseTemplate": "twinstick",
  "accentHex": "#2CEAA3",
  "bossName": "CUSTOM OVERLORD",
  "supportsTwoPlayer": true,
  "speedMultiplier": 1.2
}
```
Supported `baseTemplate` values: `twinstick`, `racer3d`, `brick`, `shmup`, `lightgun3d`.

---

## 4. Enterprise Live Services (EF Core + Redis + Orleans + SignalR + OpenTelemetry)

`GameMachine.Services` implements the complete cloud technology stack from `solution-design.md`:
- **Entity Framework Core 10 (`ArcadeDbContext`)**: Automatically connects to **PostgreSQL** via `Npgsql` when `ConnectionStrings:Postgres` is provided, and falls back seamlessly to zero-config **SQLite** locally.
- **Distributed Caching (`IDistributedCache`)**: Uses **Redis** (`StackExchangeRedis`) when `ConnectionStrings:Redis` is set, with automatic in-memory distributed caching offline.
- **Microsoft Orleans 10 (`IMatchmakingGrain` / `MatchmakingGrain`)**: Virtual actor cluster managing stateful co-op & PvP matchmaking rooms per `GameId:Region`.
- **Real-Time SignalR (`ArcadeHub` + `LiveServiceClient`)**: Live leaderboard broadcasts (`LeaderboardUpdated`), multiplayer room joins (`JoinLobby`), live score feeds (`BroadcastScore`), and **Spectator Mode (`SpectateLobby`)**.
- **OpenTelemetry Instrumentation**: ASP.NET Core tracing + custom `GameMachine.Services` metrics (`gamemachine.scores.submitted`, `gamemachine.matchmaking.joins`).
- **Steamworks & Handheld Bridge (`PlatformSdkBridge`)**: Auto-detects Steam Deck (`SteamDeck=1`) and switches to `Handheld Big-Picture` + Gamepad mode automatically.
- **Endpoints**: `GET /api/health`, `GET /api/metrics`, `GET/POST /api/leaderboards`, `POST /api/matchmaking/join`, `GET /api/tournaments`, SignalR `/hubs/arcade`.
- **Containerized Stack**: `docker compose up --build` spins up `gamemachine-services`, `postgres:17-alpine`, and `redis:7-alpine`.
- **Self-Contained Multi-Platform Installers**: Built via `scripts/build-installers.ps1` and automated on Git tags via `.github/workflows/release.yml` for `win-x64`, `linux-x64` (Linux & Steam Deck), `osx-arm64` (Apple Silicon `.app`), `osx-x64` (Intel `.app`), and Live Services.

---

*Created by Ariana Mischa Fadhila — Syubadubin Studios*
