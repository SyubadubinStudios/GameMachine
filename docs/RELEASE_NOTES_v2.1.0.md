# Game Machine v2.1.0 — HD 2D Character Sprites & Animation Overhaul

> **"100 Arcade Legends. One Machine. Endless Fun."**  
> **Created by Ariana Mischa Fadhila — Syubadubin Studios**  
> *Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*

---

## What's New in `v2.1.0`

### 1. 12 High-Craft Transparent 2D Character, Enemy & Boss Sprites
Every 2D humanoid, monster, and boss across all **17 2D game engines (70+ playable 2D titles)** has been upgraded from basic geometric shapes to cel-shaded, alpha-cropped **HD transparent sprites** with **Trilinear Mipmaps** for ultra-crisp rendering at any scale:
- **Beat'em Up & 2D Fighting**: `spr_brawler_hero` (*Streets of Rage 4* style), `spr_katana_hero` (Cyber-Ronin with glowing mint plasma katana), `spr_brawler_thug` (Cyberpunk mohawk gang enforcer), `spr_brawler_boss` (Armored Cyber-Juggernaut).
- **Run & Gun & Twin-Stick Arena**: `spr_commando_hero` (*Metal Slug HD* tactical commando), `spr_trooper_enemy` (Crimson cyber trooper), `spr_dreadnought_boss` (Armored Hover Dreadnought war machine).
- **Classic & Arcade Reborn**: `spr_chef_hero` (Master Chef with golden pepper shaker), `spr_food_bot` (Fiery chili-cyborg food-bot), `spr_dungeon_hero` (Bomber / subterranean explorer), `spr_dungeon_monster` (Winged imp-dragon monster), and `spr_cyber_athlete` (*Windjammers 2* style disc athlete).

### 2. Unified `SpriteRenderer2D` Procedural Animation Engine
- Dynamic walk bounce, squash-and-stretch, jump elevation with altitude-scaled contact shadows, attack lunge + afterimage silhouettes, razor-sleek energy slash/punch crescent arcs, guard shields, crisp hurt flashes, orbiting stun stars, and automatic left/right facing flips.
- Replaced invisible blink frames during spawn invulnerability with a translucent neon shield ring so heroes are always clearly visible.
- Upgraded classic non-humanoid entities: metallic **Neon Muncher** + animated scalloped **Cyber-Ghosts** with expressive brows/frightened faces, swept-wing **Starfighters** with twin ion thrusters, flapping **Insectoid Alien Invaders**, articulated **Cyber-Frog** & detailed **Hover Vehicles**, segmented legged **Centipedes**, and bioluminescent **Neon Mushrooms**.

### 3. Everything From `v2.0.0` Included
- GGPO-Style 120Hz Online Rollback Netplay (`[N]`) + SignalR Frame Relay + Live Rollback HUD Pill
- About & Cinematic Scrolling Credits (`[C]`) with spinning 3D Syubadubin Golden Coin Emblem
- 100 Built-In Games + 5 Official Community Mods (`105` Total)
- 12 Blender 3D Models + 15 Cover Artworks + Official App Icon + 5 GLSL Shader Packs
- Social Media Marketing & Press Kit in `docs/marketing/`

---

## Multi-Platform Self-Contained Installers (`v2.1.0` — Zero Prerequisites)

| Platform | File | Quick Install |
| :--- | :--- | :--- |
| **Windows 10/11 (x64)** | `GameMachine-v2.1.0-win-x64-installer.zip` | Extract & run `Install-GameMachine.cmd` (or `GameMachine.exe` directly) |
| **Linux & Steam Deck (x64)** | `GameMachine-v2.1.0-linux-x64-installer.tar.gz` | `tar -xzf ... && ./install.sh` |
| **macOS Apple Silicon (arm64)** | `GameMachine-v2.1.0-osx-arm64-installer.tar.gz` | Extract & run `./install.sh` (`~/Applications/Game Machine.app`) |
| **macOS Intel (x64)** | `GameMachine-v2.1.0-osx-x64-installer.tar.gz` | Extract & run `./install.sh` (`~/Applications/Game Machine.app`) |
| **Live Services Backend (Win)** | `GameMachine-v2.1.0-services-win-x64.zip` | Optional EF Core + Redis + Orleans + SignalR Rollback Relay server |
| **Live Services Backend (Linux)** | `GameMachine-v2.1.0-services-linux-x64.tar.gz` | Optional Linux server (or `docker compose up --build`) |
| **Checksums** | `SHA256SUMS.txt` | Verify SHA-256 package hashes |

---

## Verification Summary
- Build: `0 Warnings, 0 Errors` (`.NET 10.0`, `Release`).
- Automated Tests: `10/10 Passed` (Rollback Netcode, live 2-peer SignalR Frame Relay, EF Core, Microsoft Orleans 10, 5-Mod Validator, and deterministic simulation of all 105 playable games).
