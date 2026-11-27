# Game Machine — Koleksi Arcade Reborn Terbaik

> **"100 Legenda Arcade. Satu Mesin. Keseruan Tanpa Batas."**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> 🌐 **Bahasa / Language:** [English](README.md) | **Bahasa Indonesia**

[![Rilis](https://img.shields.io/github/v/release/SyubadubinStudios/GameMachine?style=flat-square&color=FFB52E)](https://github.com/SyubadubinStudios/GameMachine/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Raylib-cs](https://img.shields.io/badge/Raylib--cs-7.0.2-FF4757?style=flat-square)](https://github.com/ChrisDill/Raylib-cs)
[![Koleksi](https://img.shields.io/badge/Koleksi-100%20Game%20%2B%20Mods-2CEAA3?style=flat-square)](#100-game-arcade-siap-main--modding-sdk)

---

## Unduh & Pasang Installer (Siap Main Tanpa Instalasi .NET Terpisah)

Unduh installer mandiri sesuai sistem operasi kamu dari **[GitHub Releases (v1.0.0)](https://github.com/SyubadubinStudios/GameMachine/releases/tag/v1.0.0)** — runtime `.NET 10`, font, shader, 8 model 3D Blender, 9 seni 2D, dan Mod resmi sudah terpaket lengkap!

| Platform | Target | Unduh Installer (`v1.0.0`) | Cara Pemasangan |
| :--- | :---: | :--- | :--- |
| **Windows 10 / 11 (x64)** | `win-x64` | [GameMachine-v1.0.0-win-x64-installer.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-win-x64-installer.zip) | Ekstrak lalu klik ganda **`Install-GameMachine.cmd`** (otomatis membuat pintasan Start Menu & Desktop), atau jalankan langsung `GameMachine.exe` |
| **Linux & Steam Deck** | `linux-x64` | [GameMachine-v1.0.0-linux-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-linux-x64-installer.tar.gz) | `tar -xzf GameMachine-v1.0.0-linux-x64-installer.tar.gz && ./install.sh` (membuat entri menu XDG & perintah `gamemachine`) |
| **macOS Apple Silicon (M1–M4)** | `osx-arm64` | [GameMachine-v1.0.0-osx-arm64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-osx-arm64-installer.tar.gz) | Ekstrak lalu jalankan `./install.sh` untuk memasang **`Game Machine.app`** ke `~/Applications` |
| **macOS Intel (x64)** | `osx-x64` | [GameMachine-v1.0.0-osx-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-osx-x64-installer.tar.gz) | Ekstrak lalu jalankan `./install.sh` untuk memasang **`Game Machine.app`** ke `~/Applications` |
| **Live Services (Windows)** | `win-x64` | [GameMachine-v1.0.0-services-win-x64.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-services-win-x64.zip) | Server online opsional EF Core + Orleans + SignalR (`GameMachine.Services.exe`) |
| **Live Services (Linux)** | `linux-x64` | [GameMachine-v1.0.0-services-linux-x64.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/GameMachine-v1.0.0-services-linux-x64.tar.gz) | Server Linux opsional atau jalankan via `docker compose up --build` |
| **Verifikasi SHA-256** | Semua | [SHA256SUMS.txt](https://github.com/SyubadubinStudios/GameMachine/releases/download/v1.0.0/SHA256SUMS.txt) | Pemeriksaan integritas berkas rilis |

---

## Ringkasan Fitur Utama

- **100 Game Arcade Reborn Orisinal Bebas Hak Cipta** ditenagai **24 engine gameplay berbeda** (**30 Klasik**, **15 Beat'em Up**, **15 Pertarungan**, **15 Run & Gun**, **13 Balapan 3D**, **12 Tembak & Pesawat Rail 3D** — termasuk **30 Game 3D Sejati**).
- **UI/UX Midnight Candy Cabinet**: Pencarian Instan (`[/]`), Favorit (`[F]`), **Mode Pesta Maraton (`[P]` Party Gauntlet)**, **6 Skin Kabinet & DLC (`[F3]`)**, **Turnamen Esports & Acara Musiman (`[E]`)**, **Papan Skor Berfilter** (`Global · Negara · Teman · Musiman`), dan **Kabinet 3D Langsung**.
- **Modding SDK Komunitas (`Mods/`)**: Pemuat kartrid JSON otomatis lengkap dengan 2 mod resmi (*Syubadubin Hyper Swarm* & *Midnight Autobahn 3D*).
- **8 Model 3D Blender MCP + 9 Artwork 2D Rodin MCP + 5 Paket Shader GLSL + Shader Pencahayaan 3D Tiga Arah**.
- **Layanan Cloud Enterprise (`GameMachine.Services`)**: Menggunakan **Entity Framework Core 10** (PostgreSQL + SQLite otomatis), **Redis Distributed Cache**, **Microsoft Orleans 10 (`MatchmakingGrain`)**, **SignalR Client & Server Waktu Nyata**, **OpenTelemetry**, dan **Docker Compose**.
- **Kontrol Multi-Platform**: Bawaan **Keyboard & Mouse**, dukungan penuh **Gamepad** di menu Options, deteksi otomatis **Steam Deck Big-Picture**, dan **Touch / Mobile Overlay** interaktif.

---

## Tangkapan Layar Langsung (Live Screenshots)

### Hub Arcade 100 Game (Bahasa Indonesia & English)
![Hub Bahasa Indonesia](docs/screenshots/08-hub-indonesian.png)

### Koleksi Skin Kabinet & DLC · Papan Skor Global / Negara / Teman / Musiman
| Skin Kabinet & DLC (`[F3]`) | Papan Skor Berfilter (`[L]`) |
| :---: | :---: |
| ![Skin Kabinet](docs/screenshots/14-skins-dlc-store.png) | ![Papan Skor](docs/screenshots/15-leaderboards-scoped.png) |

### Turnamen Esports (Piala 3D Blender) & Workshop Mod Komunitas
| Turnamen Esports & Acara Musiman (`[E]`) | Tab Mod Komunitas (`Mods/`) |
| :---: | :---: |
| ![Turnamen Esports](docs/screenshots/09-tournaments-3d-trophy.png) | ![Workshop Mods](docs/screenshots/13-mods-workshop.png) |

### Menu Pengaturan Mesin & Hub Utama (English)
| Menu Pengaturan Mesin (`[O]`) | Hub 100 Game (English) |
| :---: | :---: |
| ![Pengaturan Mesin](docs/screenshots/03-options-controls.png) | ![Hub English](docs/screenshots/01-hub-launcher.png) |

### Cuplikan Gameplay 3D Blender & Klasik Isometrik
| Sunset Horizon 3D (`supercar_retro.glb`) | Canyon Rally 3D (`rally_4x4.glb`) |
| :---: | :---: |
| ![Sunset Horizon 3D](docs/screenshots/05-game-sunset-horizon-3d.png) | ![Canyon Rally 3D](docs/screenshots/10-game-canyon-rally-3d.png) |

| Afterburn Strike 3D (`starfighter_3d.glb`) | Poly Fighters 3D (`fighter_cyber.glb`) |
| :---: | :---: |
| ![Afterburn Strike 3D](docs/screenshots/11-game-afterburn-strike-3d.png) | ![Poly Fighters 3D](docs/screenshots/06-game-poly-fighters-3d.png) |

| Crisis Protocol 3D (`mech_drone.glb`) | Prism Pyramid (Isometrik Reborn) |
| :---: | :---: |
| ![Crisis Protocol 3D](docs/screenshots/07-game-crisis-protocol-3d.png) | ![Prism Pyramid](docs/screenshots/12-game-prism-pyramid.png) |

| Neon Muncher (Labirin Neon) | Pratinjau Supercar 3D Blender |
| :---: | :---: |
| ![Neon Muncher](docs/screenshots/04-game-neon-muncher.png) | ![3D Supercar Bay](docs/screenshots/02-hub-3d-showcase.png) |

---

## 100 Game Arcade Siap Main + Modding SDK

| Kategori | Jumlah | Ragam Gameplay & Fitur Utama |
| :--- | :---: | :--- |
| **Arcade Klasik** | **30** | Labirin Neon, Formasi Galaksi, Asteroid Fisika (2P), Penyeberang Jalan, Panjat Baja, Pertahanan Orbital, Kawanan Kelabang, Penggali Bawah Tanah, Piramida Kubus Isometrik, Susun Burger Dapur, Pemecah Blok Neon (2P), Perangkap Gelembung (2P), Olahraga Cakram Siber (2P), Labirin Bom Dungeon (2P) |
| **Beat'em Up** | **15** | Game baku hantam 2.5D ko-op 1P/2P (jalanan hujan, jalan raya jura, pedang mitos, gorong-gorong, dojo siber, pelabuhan, sarang alien) dengan Bos unik |
| **Pertarungan** | **15** | 6 Petarung Turnamen 2D + 4 Duel Katana/Senjata 2D + **5 Arena Pertarungan 3D Sejati Blender** (1P vs AI & 2P PvP Lokal) |
| **Run & Gun** | **15** | 6 Komando Platform 8-Arah + 5 Arena Twin-Stick 360° + 4 Shmup Antariksa Gulir Samping Option-Pod (semua 1P/2P) |
| **Balapan 3D** | **13** | **Semua 3D Sejati**: 4 Supercar Pantai Synthwave (`supercar_retro.glb`) + 4 Sirkuit GT (`gt_racer.glb`) + 5 Reli Off-Road 4x4 (`rally_4x4.glb`) |
| **Tembak & Rail 3D** | **12** | **Semua 3D Sejati**: 6 Tembak Rail Berlindung & Isi Ulang (`mech_drone.glb`) + 6 Tempur Pesawat Rail 3D (`starfighter_3d.glb`) |
| **Mod Komunitas** | **2+ ∞** | Otomatis dimuat dari `Mods/*/mod.json` (*Syubadubin Hyper Swarm*, *Midnight Autobahn 3D*, serta mod kustom buatanmu!) |

---

## Build dari Kode Sumber

```bash
git clone https://github.com/SyubadubinStudios/GameMachine.git
cd GameMachine

# Kompilasi & jalankan seluruh Unit Test + Integration Test (EF Core + Orleans + SignalR + 100 Game)
dotnet build GameMachine.sln -c Release
dotnet test GameMachine.sln -c Release

# Jalankan Aplikasi Desktop/Handheld Game Machine
dotnet run --project src/GameMachine.Launcher -c Release

# Opsional: Jalankan Layanan Online (EF Core + Redis + Orleans + SignalR + OpenTelemetry)
dotnet run --project src/GameMachine.Services -c Release
# Atau via Docker Compose lengkap:
docker compose up --build

# Membuat ulang seluruh installer multi-platform secara lokal:
.\scripts\build-installers.ps1 -Version "1.0.0"
```

---

## Dokumentasi Lengkap

| Topik | Bahasa Indonesia | English |
| :--- | :--- | :--- |
| **README Utama & Unduhan** | [README.id.md](README.id.md) | [README.md](README.md) |
| **Arsitektur, Layanan Cloud & Modding SDK** | [docs/id/arsitektur.md](docs/id/arsitektur.md) | [docs/en/architecture.md](docs/en/architecture.md) |
| **Panduan 100 Game, Turnamen & Kontrol** | [docs/id/panduan-game-dan-kontrol.md](docs/id/panduan-game-dan-kontrol.md) | [docs/en/games-and-controls.md](docs/en/games-and-controls.md) |
| **Roadmap & Progres Lengkap** | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) |

---

## Kredit Pembuat

**Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
*Created by Ariana Mischa Fadhila — Syubadubin Studios*
