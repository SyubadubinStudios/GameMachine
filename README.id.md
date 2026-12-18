# Game Machine — Koleksi Arcade Reborn Terbaik

> **"100 Legenda Arcade. Satu Mesin. Keseruan Tanpa Batas."**  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> 🌐 **Bahasa / Language:** [English](README.md) | **Bahasa Indonesia**

[![Rilis](https://img.shields.io/github/v/release/SyubadubinStudios/GameMachine?style=flat-square&color=FFB52E)](https://github.com/SyubadubinStudios/GameMachine/releases/latest)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Raylib-cs](https://img.shields.io/badge/Raylib--cs-7.0.2-FF4757?style=flat-square)](https://github.com/ChrisDill/Raylib-cs)
[![Koleksi](https://img.shields.io/badge/Koleksi-105%20Game%20Siap%20Main-2CEAA3?style=flat-square)](#100-game-arcade-siap-main--5-mod-resmi)
[![Netplay](https://img.shields.io/badge/Netplay-GGPO%20Rollback%20120Hz-00E5FF?style=flat-square)](#pembaruan-utama-v200)

---

## Unduh & Pasang Installer Multi-Platform (`v2.2.0` — Termasuk Android APK & Google Play AAB)

Unduh installer sesuai perangkat kamu dari **[GitHub Releases (`v2.2.0`)](https://github.com/SyubadubinStudios/GameMachine/releases/tag/v2.2.0)** — runtime `.NET 10`, font, shader GLSL 330 + OpenGL ES 3.0, **12 model 3D Blender**, **19 sprite 2D HD transparan**, **12 sprite sheet animasi keyframe `sprite-gen`**, **15 artwork sampul 2D**, Ikon Aplikasi resmi, serta **5 Mod komunitas resmi (total 105 game siap main)** sudah terpaket lengkap!

| Platform | Target / ABI | Unduh Installer (`v2.2.0`) | Cara Pemasangan |
| :--- | :---: | :--- | :--- |
| **Android 7.0–16 (APK)** | `arm64-v8a` / `armeabi-v7a` / `x86_64` | [GameMachine-v2.2.0-android-universal.apk](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-android-universal.apk) | APK universal bertanda tangan 16 KB page-aligned (`scripts/build-android.ps1` / `scripts/deploy-android.ps1`) |
| **Google Play Store (AAB)** | Bundle Universal | `release-artifacts/GameMachine-v2.2.0-android-playstore.aab` | Android App Bundle siap unggah + paket lengkap publikasi Play Store di [`store/google-play/`](store/google-play/README.md) |
| **Windows 10 / 11 (x64)** | `win-x64` | [GameMachine-v2.2.0-win-x64-installer.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-win-x64-installer.zip) | Ekstrak lalu klik ganda **`Install-GameMachine.cmd`** (membuat pintasan Start Menu & Desktop berikon resmi), atau jalankan langsung `GameMachine.exe` |
| **Linux & Steam Deck** | `linux-x64` | [GameMachine-v2.2.0-linux-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-linux-x64-installer.tar.gz) | `tar -xzf GameMachine-v2.2.0-linux-x64-installer.tar.gz && ./install.sh` (membuat menu XDG berikon & perintah `gamemachine`) |
| **macOS Apple Silicon (M1–M4)** | `osx-arm64` | [GameMachine-v2.2.0-osx-arm64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-osx-arm64-installer.tar.gz) | Ekstrak lalu jalankan `./install.sh` untuk memasang **`Game Machine.app`** ke `~/Applications` |
| **macOS Intel (x64)** | `osx-x64` | [GameMachine-v2.2.0-osx-x64-installer.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-osx-x64-installer.tar.gz) | Ekstrak lalu jalankan `./install.sh` untuk memasang **`Game Machine.app`** ke `~/Applications` |
| **Live Services (Windows)** | `win-x64` | [GameMachine-v2.2.0-services-win-x64.zip](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-services-win-x64.zip) | Server online opsional EF Core + Orleans + SignalR Rollback Relay (`GameMachine.Services.exe`) |
| **Live Services (Linux)** | `linux-x64` | [GameMachine-v2.2.0-services-linux-x64.tar.gz](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/GameMachine-v2.2.0-services-linux-x64.tar.gz) | Server Linux opsional atau jalankan via `docker compose up --build` |
| **Verifikasi SHA-256** | Semua | [SHA256SUMS.txt](https://github.com/SyubadubinStudios/GameMachine/releases/download/v2.2.0/SHA256SUMS.txt) | Pemeriksaan integritas berkas rilis |

---

## Pembaruan Utama `v2.2.0`

- **Rilis Resmi Android & Paket Publikasi Google Play Store (`com.syubadubinstudios.gamemachine`)**: Host `.NET 10` Android `NativeActivity` (`src/GameMachine.Android`) dengan library native **Raylib 5.5 OpenGL ES 3.0** (`arm64-v8a`, `armeabi-v7a`, `x86_64`) **16 KB page-aligned**, **Kontroler Arcade Multi-Touch** (analog stick + `ATK`/`JUMP`/`DASH`/`ULT` + `|| PAUSE` + bidik sentuh Light Gun 3D + geser katalog), APK & Play Store AAB bertanda tangan (`scripts/build-android.ps1`), serta paket lengkap grafis, listing EN/ID, formulir Data Safety & IARC, 20 screenshot Phone/Tablet, dan halaman web Kebijakan Privasi/Ketentuan/Bantuan di [`store/google-play/`](store/google-play/README.md).
- **Animasi Keyframe Multi-Frame dengan `sprite-gen`**: 12 sprite sheet multi-baris (`Assets/Sprites/Sheets/sheets_manifest.json`) memadukan strip aksi 4-frame Rodin GPT Image Flare (`sprite-gen slice-sheet`) dengan animasi napas idle halus (`sprite-gen breathe --mode smooth`).
- **Remake Sprite Klasik 2D HD & Ikon Aplikasi**: Pembaruan 7 sprite klasik HD transparan via Rodin GPT Image Flare (`spr_chomper_open`, `spr_chomper_closed`, `spr_cyber_ghost`, `spr_starfighter`, `spr_alien_drone`, `spr_cyber_frog`, `spr_hover_car`, ditambah `spr_cyber_athlete` dan ikon adaptif kabinet emas baru).

- **Peningkatan Total Sprite Karakter & Musuh 2D HD (`v2.1.0`)**: Seluruh **17 engine game 2D (70+ judul)** ditingkatkan dari *basic shape* menjadi **12 sprite HD transparan cel-shaded** (Trilinear Mipmaps) + engine animasi **`SpriteRenderer2D`** (pantulan jalan, lompat, lunge serang + tebasan sabit energi, perisai guard, bintang stun, serta pesawat tempur, hantu siber bergelombang, katak artikulasi & kelabang siber detail).

- **Online Rollback Netplay (`[N]`)**: Netcode deterministik **120Hz Input-Delay + Rollback ala GGPO** (`NetInputPacket` 12-byte, ring buffer 128-frame tanpa alokasi memori, prediksi input, deteksi misprediksi & pemutaran ulang deterministik), relay frame waktu nyata via **SignalR `ArcadeHub`** & pengukuran ping RTT otomatis, **Lobi Netplay Rollback**, serta pil telemetri langsung pada HUD (`ROOM · PING · DELAY · RB · FRAME`).
- **Layar About & Cinematic Scrolling Credits (`[C]` / `ABOUT`)**: Animasi starfield antariksa paralaks, guliran kredit otomatis interaktif (bisa Fast-Forward `3.2×`, Rewind, Jeda, dan Ulangi), ditemani **Emblem Koin Emas 3D Blender (`arcade_coin_emblem.glb`)** yang berputar langsung!
- **12 Model 3D Blender Kustom (`.glb`)**: Tambahan **`cyber_samurai.glb`** (karakter 3D aktif di *Cyber Dojo 3D* & *Apex Champion 3D*), **`boss_dreadnought.glb`**, **`mecha_rex.glb`**, dan **`arcade_coin_emblem.glb`**.
- **15 Artwork 2D Kustom + Ikon Aplikasi Resmi**: Sampul kustom unggulan (`art_neon_muncher`, `art_canyon_rally`, `art_afterburn_strike`, `art_prism_pyramid`, `art_dino_strikers`) serta ikon resmi **`app_icon.ico`** / **`app_icon.png`** pada Windows EXE, jendela aplikasi, Linux `.desktop`, dan macOS `.app`.
- **5 Mod Komunitas Resmi (Total `105` Game Siap Main)**: Meliputi kelima template Modding SDK (`twinstick`, `racer3d`, `brick`, `shmup`, `lightgun3d`) lengkap dengan validator manifest `ModLoader.ValidateManifest`.

---

## Tangkapan Layar Langsung (Live Screenshots)

### Hub Arcade 105 Game (Bahasa Indonesia & English)
![Hub Bahasa Indonesia](docs/screenshots/08-hub-indonesian.png)

### Lobi Netplay Rollback (`[N]`) · Pertarungan 3D Cyber Samurai dengan HUD Rollback
| Lobi Online Rollback Netplay (`[N]`) | Cyber Dojo 3D (`cyber_samurai.glb`) + HUD Rollback Aktif |
| :---: | :---: |
| ![Lobi Netplay Rollback](docs/screenshots/16-netplay-rollback-lobby.png) | ![Cyber Dojo 3D Netplay](docs/screenshots/17-game-cyber-dojo-3d-netplay.png) |

### About & Cinematic Scrolling Credits (`[C]`) · Workshop 5 Mod Komunitas Resmi
| About & Cinematic Scrolling Credits (`arcade_coin_emblem.glb`) | Workshop Mod Komunitas (`5 Mod Resmi`) |
| :---: | :---: |
| ![About & Scrolling Credits](docs/screenshots/18-about-scrolling-credits.png) | ![Workshop Mods](docs/screenshots/13-mods-workshop.png) |

### Koleksi Skin Kabinet & DLC · Papan Skor Berfilter
| Skin Kabinet & DLC (`[F3]`) | Papan Skor Global / Negara / Teman / Musiman (`[L]`) |
| :---: | :---: |
| ![Skin Kabinet](docs/screenshots/14-skins-dlc-store.png) | ![Papan Skor](docs/screenshots/15-leaderboards-scoped.png) |

### Turnamen Esports (Piala 3D Blender) · Menu Pengaturan Mesin
| Turnamen Esports & Acara Musiman (`[E]`) | Menu Pengaturan Mesin (`[O]`) |
| :---: | :---: |
| ![Turnamen Esports](docs/screenshots/09-tournaments-3d-trophy.png) | ![Pengaturan Mesin](docs/screenshots/03-options-controls.png) |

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

| Neon Muncher (Chomper Metalik & Cyber-Ghosts) | Hub Utama 105 Game (English) |
| :---: | :---: |
| ![Neon Muncher](docs/screenshots/04-game-neon-muncher.png) | ![Hub English](docs/screenshots/01-hub-launcher.png) |

### Sprite Karakter & Musuh 2D HD Terbaru (`SpriteRenderer2D` + 12 Sprite Transparan HD)
| Metro Brawlers (Street Brawler vs Cyberpunk Thugs) | Ronin Clash (Duel Katana Cyber Ronin 1v1) |
| :---: | :---: |
| ![Metro Brawlers HD 2D](docs/screenshots/19-game-metro-brawlers-hd2d.png) | ![Ronin Clash HD 2D](docs/screenshots/20-game-ronin-clash-hd2d.png) |

| Chrome Commando (Komando Taktis vs Cyber Troopers) | Bistro Blitz (Master Chef vs Chili Food-Bots) |
| :---: | :---: |
| ![Chrome Commando HD 2D](docs/screenshots/21-game-chrome-commando-hd2d.png) | ![Bistro Blitz HD 2D](docs/screenshots/22-game-bistro-blitz-hd2d.png) |

### Kontroler Multi-Touch Android & Remake Sprite Klasik HD (`v2.2.0`)
| Kontroler Multi-Touch Android (Metro Brawlers) | Kontroler Multi-Touch 3D (Sunset Horizon 3D) |
| :---: | :---: |
| ![Android Touch Metro Brawlers](docs/screenshots/25-android-touch-metro-brawlers.png) | ![Android Touch Sunset Horizon 3D](docs/screenshots/26-android-touch-sunset-horizon-3d.png) |

| Star Vanguard (Remake Starfighter & Alien Drones HD) | Skyline Crossing (Remake Cyber-Frog & Hover Cars HD) |
| :---: | :---: |
| ![Star Vanguard HD](docs/screenshots/23-game-star-vanguard-hd.png) | ![Skyline Crossing HD](docs/screenshots/24-game-skyline-crossing-hd.png) |

---

## 100 Game Arcade Siap Main + 5 Mod Resmi

| Kategori | Jumlah | Ragam Gameplay & Fitur Utama |
| :--- | :---: | :--- |
| **Arcade Klasik** | **30** | Labirin Neon, Formasi Galaksi, Asteroid Fisika (2P), Penyeberang Jalan, Panjat Baja, Pertahanan Orbital, Kawanan Kelabang, Penggali Bawah Tanah, Piramida Kubus Isometrik, Susun Burger Dapur, Pemecah Blok Neon (2P), Perangkap Gelembung (2P), Olahraga Cakram Siber (2P), Labirin Bom Dungeon (2P) |
| **Beat'em Up** | **15** | Game baku hantam 2.5D ko-op 1P/2P (jalanan hujan, jalan raya jura `mecha_rex.glb`, pedang mitos, gorong-gorong, dojo siber, pelabuhan, sarang alien) dengan Bos unik |
| **Pertarungan** | **15** | 6 Petarung Turnamen 2D + 4 Duel Katana/Senjata 2D + **5 Arena Pertarungan 3D Sejati Blender** (`fighter_cyber.glb` & `cyber_samurai.glb`, 1P/2P + Rollback Netplay Online) |
| **Run & Gun** | **15** | 6 Komando Platform 8-Arah (`boss_dreadnought.glb`) + 5 Arena Twin-Stick 360° + 4 Shmup Antariksa Gulir Samping Option-Pod (semua 1P/2P) |
| **Balapan 3D** | **13** | **Semua 3D Sejati**: 4 Supercar Pantai Synthwave (`supercar_retro.glb`) + 4 Sirkuit GT (`gt_racer.glb`) + 5 Reli Off-Road 4x4 (`rally_4x4.glb`) |
| **Tembak & Rail 3D** | **12** | **Semua 3D Sejati**: 6 Tembak Rail Berlindung & Isi Ulang (`mech_drone.glb`) + 6 Tempur Pesawat Rail 3D (`starfighter_3d.glb`) |
| **Mod Komunitas Resmi** | **5+ ∞** | Otomatis dimuat & divalidasi dari `Mods/*/mod.json`: `Cyber Brick Fever`, `Graviton Zenith DX`, `Midnight Autobahn 3D`, `Neon Precinct Zero 3D`, `Syubadubin Hyper Swarm` |

---

## Build dari Kode Sumber

```bash
git clone https://github.com/SyubadubinStudios/GameMachine.git
cd GameMachine

# Kompilasi & jalankan seluruh 10 Unit Test + Integration Test (Rollback Netcode + SignalR Relay + EF Core + Orleans + 105 Game)
dotnet build GameMachine.sln -c Release
dotnet test GameMachine.sln -c Release

# Jalankan Aplikasi Desktop/Handheld Game Machine
dotnet run --project src/GameMachine.Launcher -c Release

# Opsional: Jalankan Layanan Online (EF Core + Redis + Orleans + SignalR Rollback Hub + OpenTelemetry)
dotnet run --project src/GameMachine.Services -c Release
# Atau via Docker Compose lengkap:
docker compose up --build

# Membuat ulang seluruh installer multi-platform secara lokal:
.\scripts\build-installers.ps1 -Version "2.1.0"
```

---

## Dokumentasi Lengkap

| Topik | Bahasa Indonesia | English |
| :--- | :--- | :--- |
| **README Utama & Unduhan** | [README.id.md](README.id.md) | [README.md](README.md) |
| **Arsitektur, Rollback Netplay & Modding SDK** | [docs/id/arsitektur.md](docs/id/arsitektur.md) | [docs/en/architecture.md](docs/en/architecture.md) |
| **Panduan 105 Game, Netplay, Turnamen & Kontrol** | [docs/id/panduan-game-dan-kontrol.md](docs/id/panduan-game-dan-kontrol.md) | [docs/en/games-and-controls.md](docs/en/games-and-controls.md) |
| **Kit Marketing Sosial Media & Pers** | [docs/marketing/README.md](docs/marketing/README.md) · [Konten ID](docs/marketing/social-media-copy-id.md) | [docs/marketing/README.md](docs/marketing/README.md) · [EN Copy](docs/marketing/social-media-copy-en.md) |
| **Roadmap & Progres Lengkap** | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) | [PLAN.md](PLAN.md) · [Progress.md](Progress.md) |

---

## Kredit Pembuat

**Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
*Created by Ariana Mischa Fadhila — Syubadubin Studios*
