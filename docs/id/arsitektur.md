# Panduan Arsitektur Teknis, Layanan Online & Modding SDK

> **Game Machine — Rilis v2.0.0 (100 Game + 5 Mod + Netplay Rollback GGPO + 12 Model 3D Blender)**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> 🌐 [English](../en/architecture.md) | **Bahasa Indonesia**

---

## 1. Arsitektur Multi-Proyek `.NET 10`

```text
+-------------------------------------------------------------------------+
|  GameMachine.Launcher  (Hub 100 Game, Kabinet 3D, Turnamen, Tab Mods)   |
+-------------------------------------------------------------------------+
                   |                                     |
                   v                                     v
+--------------------------------------+  +-------------------------------+
|  GameMachine.Games                   |  |  GameMachine.Services         |
|  24 Engine Unik -> 100 Judul Game    |  |  ASP.NET Core + SignalR Hub   |
|  + Kartrid Mod Komunitas Dinamis     |  |  Matchmaking + Metrik + YAML  |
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
|  GameMachine.Engine    (Pool VFX, 5 Paket Shader, Shader Lit3D,         |
|                         Audio Synth, InputManager, Mode Handheld/Touch) |
+-------------------------------------------------------------------------+
```

---

## 2. Optimasi Performa, Memori & Pipeline Aset

- **Simulasi Fixed-Timestep 120 Hz** (`1/120 detik`) memastikan fisika dan respons kontrol konsisten pada layar 60/120/144 Hz.
- **Zero-Allocation Hot-Loop Pooling**: `ParticleSystem` (`Particle[2048]`, `Shockwave[64]`, `LightningBolt[32]`, `FloatingPopup[64]`) dan seluruh 24 engine game menggunakan array `struct[]` pra-alokasi dan `stackalloc`.
- **5 Paket Shader Komunitas (`Assets/Shaders/postprocess.fs`)**: `Candy HDR Bloom`, `Arcade CRT Phosphor`, `Neon Synthwave`, `Emerald Matrix`, dan `Pocket Amber CRT`.
- **12 Model 3D Blender MCP (`.glb`)** dengan shader pencahayaan 3 arah (`lit3d.vs` / `lit3d.fs`): `arcade_cabinet`, `supercar_retro`, `gt_racer`, `fighter_cyber`, `mech_drone`, `rally_4x4`, `starfighter_3d`, `trophy_cup`, `cyber_samurai`, `boss_dreadnought`, `mecha_rex`, dan `arcade_coin_emblem`.
- **15 Artwork 2D Rodin MCP (GPT Image Flare) + Ikon Resmi**: `hub_hero`, 6 banner kategori, `cat_tournaments`, `cat_mods`, 5 sampul unggulan kustom (`art_neon_muncher`, `art_canyon_rally`, `art_afterburn_strike`, `art_prism_pyramid`, `art_dino_strikers`), serta `app_icon.png` / `Assets/app_icon.ico`.
- **Netcode Rollback 120Hz ala GGPO (`GameMachine.Engine/RollbackNetcode.cs`)**: Paket input terkuantisasi 12-byte (`NetInputPacket`), ring buffer 128-frame pra-alokasi, input delay `0–4f`, prediksi & deteksi misprediksi, pemutaran ulang deterministik (`ConsumeRollback`), serta relay frame SignalR (`SendInputFrame` / `RequestSyncPing`).

---

## 3. Modding SDK Komunitas (`Mods/`)

Cukup tambahkan folder baru berisi `mod.json` di direktori `Mods/` lalu buka Game Machine — kartrid mod otomatis muncul di tab **`MODS`** dan langsung bisa dimainkan!

```json
{
  "id": "mod-kustom-saya",
  "title": "Neon Hyper Blitz",
  "author": "Nama Pembuat",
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
Nilai `baseTemplate` yang didukung: `twinstick`, `racer3d`, `brick`, `shmup`, `lightgun3d`.

---

## 4. Layanan Cloud Enterprise (EF Core + Redis + Orleans + SignalR + OpenTelemetry)

`GameMachine.Services` mengimplementasikan seluruh tumpukan cloud dari `solution-design.md`:
- **Entity Framework Core 10 (`ArcadeDbContext`)**: Otomatis terhubung ke **PostgreSQL** (`Npgsql`) saat `ConnectionStrings:Postgres` diisi, dan memakai **SQLite** otomatis tanpa konfigurasi saat berjalan lokal.
- **Distributed Caching (`IDistributedCache`)**: Menggunakan **Redis** (`StackExchangeRedis`) di Docker/Cloud dengan fallback memori otomatis saat offline.
- **Microsoft Orleans 10 (`IMatchmakingGrain` / `MatchmakingGrain`)**: Aktor virtual terdistribusi yang mengelola ruang matchmaking ko-op & PvP per `GameId:Region`.
- **SignalR Waktu Nyata (`ArcadeHub` + `LiveServiceClient`)**: Siaran papan skor langsung (`LeaderboardUpdated`), gabung lobi (`JoinLobby`), skor langsung (`BroadcastScore`), dan **Mode Penonton (`SpectateLobby`)**.
- **OpenTelemetry**: Tracing ASP.NET Core serta metrik kustom `GameMachine.Services` (`gamemachine.scores.submitted`, `gamemachine.matchmaking.joins`).
- **Steamworks & Handheld Bridge (`PlatformSdkBridge`)**: Mendeteksi Steam Deck (`SteamDeck=1`) secara otomatis dan beralih ke mode `Handheld Big-Picture` + Gamepad.
- **Installer Mandiri Multi-Platform**: Dibangun otomatis lewat `scripts/build-installers.ps1` dan GitHub Actions (`.github/workflows/release.yml`) untuk `win-x64`, `linux-x64` (Linux & Steam Deck), `osx-arm64` (Apple Silicon `.app`), `osx-x64` (Intel `.app`), serta Live Services.

---

*Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*
