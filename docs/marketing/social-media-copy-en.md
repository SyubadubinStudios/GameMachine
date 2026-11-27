# Game Machine v2.0 — Global Social Media Marketing & Press Copy (English)

> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> **Official Free Download (Multi-Platform):** `https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.0.0`

---

## 1. X (Twitter) — 6-Tweet Launch Thread

**Attach to Tweet 1:** [`promo-01-launch-banner-landscape.png`](promo-01-launch-banner-landscape.png)

- **1/6:**
  > 🕹️ **GAME MACHINE v2.0 is officially LIVE!**
  > 
  > 100 original built-in arcade games + 5 official mods in ONE modern 120 FPS arcade cabinet — powered by .NET 10, Raylib-cs, 12 Blender 3D models & GGPO-style Rollback Netplay!
  > 
  > Free self-contained installers for Windows, Linux/Steam Deck & macOS. 🧵👇

- **2/6 (Attach [`promo-04-youtube-thumbnail.png`](promo-04-youtube-thumbnail.png)):**
  > 🔥 Built across **24 distinct gameplay engines** — zero filler:
  > • 30 Classic Arcade (Maze, 2P Asteroids, Isometric Pyramid, Bomber)
  > • 15 Co-op Beat'em Ups
  > • 15 Fighters (including 5 True 3D Blender Arena Fighters!)
  > • 15 Run & Gun / Twin-Stick / Shmups
  > • 13 True 3D Racers
  > • 12 True 3D Light Gun & Rail Shooters

- **3/6 (Attach [`../screenshots/17-game-cyber-dojo-3d-netplay.png`](../screenshots/17-game-cyber-dojo-3d-netplay.png)):**
  > ⚔️ New in v2.0: **120Hz GGPO-Style Rollback Netplay!**
  > 
  > Compact 12-byte quantized input packets, pre-allocated 128-frame zero-allocation ring buffers, input prediction + deterministic replay, live SignalR frame relay, and an in-game Rollback telemetry HUD.

- **4/6 (Attach [`promo-06-modding-sdk-square.png`](promo-06-modding-sdk-square.png)):**
  > 🧩 Build your own arcade game in 60 seconds with the **Zero-Recompile JSON Modding SDK**!
  > 
  > Drop a `mod.json` folder into `Mods/` and it instantly appears as a playable cartridge. v2.0 ships with **5 official mods** spanning all 5 SDK templates (`twinstick`, `racer3d`, `brick`, `shmup`, `lightgun3d`).

- **5/6 (Attach [`../screenshots/18-about-scrolling-credits.png`](../screenshots/18-about-scrolling-credits.png)):**
  > ✨ Packed with love for arcade culture:
  > • 5 Community GLSL Shader Packs (HDR Bloom, CRT Phosphor, Synthwave, Emerald, Amber)
  > • Steam Deck Big-Picture auto-detection + Touch Overlay
  > • Interactive **About & Cinematic Scrolling Credits** with a live 3D Golden Coin Emblem
  > • Instant EN / Indonesian toggle (`[F2]`)

- **6/6:**
  > ⬇️ Download zero-prerequisite installers now (no .NET install required):
  > https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.0.0
  > 
  > Created by Ariana Mischa Fadhila — Syubadubin Studios.
  > Drop a ⭐ on GitHub if you love retro-modern arcade games! #GameDev #IndieGame #DotNet #Raylib #Arcade

---

## 2. Reddit Community Posts (Tailored by Subreddit)

### A. `r/indiegaming` & `r/arcade`
**Title:** `I built a free 105-game modern arcade collection with 30 true 3D games, GGPO-style 120Hz Rollback Netplay, and a JSON Modding SDK (Windows, Linux/Steam Deck, macOS)`  
**Visual:** [`promo-01-launch-banner-landscape.png`](promo-01-launch-banner-landscape.png) + [`../screenshots/17-game-cyber-dojo-3d-netplay.png`](../screenshots/17-game-cyber-dojo-3d-netplay.png)

```markdown
Hey everyone! We just released **Game Machine v2.0.0** (created by Ariana Mischa Fadhila — Syubadubin Studios).

Instead of an emulator frontend, every game is an original copyright-safe playable title running natively at 120 FPS on **.NET 10 + Raylib-cs**:
- **100 built-in games across 24 engines** (Classic, Beat'em Up, 2D & 3D Fighting, Run & Gun, 3D Racing, 3D Light Gun & Rail Shooters) + **5 official JSON mods**
- **GGPO-style 120Hz Rollback Netplay** with configurable `0–4f` input delay, live SignalR relay, and Rollback HUD telemetry
- **12 custom Blender 3D models**, 5 GLSL shader packs (HDR Bloom, CRT, Synthwave, Emerald, Amber), and procedural FM synthwave audio
- **Steam Deck Big-Picture auto-detect**, full Keyboard/Mouse + Gamepad support, Party Gauntlet mode, Esports Tournaments, and a cinematic scrolling credits theater!

Self-contained zero-prerequisite installers for Windows, Linux/Steam Deck, and macOS (Apple Silicon & Intel) are free on GitHub:
https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.0.0

Would love your feedback on the netplay feel and which classic archetype we should expand next!
```

### B. `r/dotnet` & `r/csharp`
**Title:** `Show r/dotnet: Game Machine v2.0 — 105-game 2D/3D arcade platform built with .NET 10, Raylib-cs, GGPO Rollback Netcode, SignalR, Microsoft Orleans 10 & EF Core 10`  
**Visual:** [`promo-06-modding-sdk-square.png`](promo-06-modding-sdk-square.png)

```markdown
Wanted to share what modern **.NET 10** can do for real-time 120 FPS native 2D/3D gaming!

**Game Machine v2.0** combines a high-performance Raylib-cs client with a full enterprise cloud backend:
- **Client**: Zero-allocation `struct[]` VFX pools, 120Hz fixed-timestep loop, 12 `.glb` Blender models with custom 3-point GLSL lighting (`lit3d.vs/fs`), 5 post-process shader packs, and a 12-byte quantized `NetInputPacket` GGPO Rollback engine.
- **Live Services (`GameMachine.Services`)**: ASP.NET Core .NET 10, EF Core 10 (PostgreSQL + zero-config SQLite fallback), Redis distributed cache, Microsoft Orleans 10 `MatchmakingGrain`, SignalR `ArcadeHub` frame relay + RTT ping, and OpenTelemetry instrumentation.
- **Verification**: `0 warnings / 0 errors` and full xUnit + `WebApplicationFactory` integration tests covering two-peer live SignalR frame relay, Orleans matchmaking, EF Core persistence, and deterministic simulation across all 105 games.

Repo & Multi-Platform Releases: https://github.com/SyubadubinStudios/GameMachine
```

---

## 3. LinkedIn — Engineering & Product Launch Post

**Visual:** [`promo-02-instagram-square-hero.png`](promo-02-instagram-square-hero.png)

```text
🕹️ Proud to share the v2.0.0 release of Game Machine — Ultimate Arcade Reborn Collection by Ariana Mischa Fadhila (Syubadubin Studios)!

We set out to answer a fun engineering question: what does a classic arcade cabinet look like when re-imagined with modern .NET 10, native 3D rendering, deterministic rollback netcode, and cloud-native multiplayer?

What shipped in v2.0.0:
✅ 105 Playable Arcade Titles (100 built-in across 24 engines + 5 official JSON mods)
✅ GGPO-Style 120Hz Rollback Netplay (12-byte packets, 128-frame ring buffers, SignalR frame relay, Orleans 10 MatchmakingGrain)
✅ 12 Custom Blender 3D Models, 15 Bespoke 2D Artworks & 5 Community GLSL Shader Packs
✅ Zero-Recompile Modding SDK & Cinematic Scrolling Credits Theater
✅ Self-Contained Installers for Windows, Linux/Steam Deck, and macOS (Apple Silicon & Intel)

Explore the source code or try the free installers here:
👉 https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.0.0

#DotNet10 #GameDevelopment #Raylib #Multiplayer #RollbackNetcode #OpenSource #IndieGames #SyubadubinStudios
```

---

## 4. Short Press Kit Fact Sheet

- **Title:** Game Machine — Ultimate Arcade Reborn Collection (`v2.0.0`)
- **Creator & Publisher:** Ariana Mischa Fadhila — Syubadubin Studios
- **Genre:** Multi-Genre Arcade Collection (Classic, Beat'em Up, 2D/3D Fighting, Run & Gun, 3D Racing, 3D Light Gun & Rail Combat)
- **Platforms:** Windows 10/11 (x64), Linux & Steam Deck (x64), macOS (Apple Silicon & Intel)
- **Price:** Free / Open Source
- **Languages:** English & Bahasa Indonesia (instant runtime toggle)
- **Website & Downloads:** https://github.com/SyubadubinStudios/GameMachine
- **Key Features:** 105 Playable Games, 120Hz GGPO Rollback Netplay, 12 Blender 3D Models, 5 GLSL Shader Packs, Zero-Recompile JSON Modding SDK, Esports Tournaments, Party Gauntlet Mode, Cabinet Skins Workshop, About & Cinematic Scrolling Credits.
