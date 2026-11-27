namespace GameMachine.Engine;

public enum AppLanguage
{
    English,
    Indonesian
}

/// <summary>
/// Complete bilingual localization provider (English & Bahasa Indonesia) with instant runtime switching.
/// </summary>
public static class Localization
{
    public static AppLanguage Current { get; set; } = AppLanguage.English;

    private static readonly Dictionary<string, (string En, string Id)> Table = new(StringComparer.OrdinalIgnoreCase)
    {
        ["app.title"]              = ("GAME MACHINE", "GAME MACHINE"),
        ["app.subtitle"]           = ("ULTIMATE ARCADE REBORN COLLECTION", "KOLEKSI ARCADE REBORN TERBAIK"),
        ["app.tagline"]            = ("100 Arcade Legends. One Machine. Endless Fun.", "100 Legenda Arcade. Satu Mesin. Keseruan Tanpa Batas."),
        ["app.credit.short"]       = ("By Ariana Mischa Fadhila · Syubadubin Studios", "Oleh Ariana Mischa Fadhila · Syubadubin Studios"),
        ["app.credit.full"]        = ("Created by Ariana Mischa Fadhila of Syubadubin Studios", "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios"),

        // Categories
        ["cat.all"]                = ("ALL GAMES", "SEMUA GAME"),
        ["cat.classic"]            = ("CLASSIC", "KLASIK"),
        ["cat.beatemup"]           = ("BEAT'EM UP", "BEAT'EM UP"),
        ["cat.fighting"]           = ("FIGHTING", "PERTARUNGAN"),
        ["cat.rungun"]             = ("RUN & GUN", "RUN & GUN"),
        ["cat.racing"]             = ("RACING 3D", "BALAPAN 3D"),
        ["cat.lightgun"]           = ("LIGHT GUN 3D", "TEMBAK 3D"),
        ["cat.mods"]               = ("MODS", "MODS"),

        // Hub actions & labels
        ["hub.play"]               = ("LAUNCH GAME", "MAIN SEKARANG"),
        ["hub.play_2p"]            = ("2P CO-OP / VS", "2P KO-OP / VS"),
        ["hub.options"]            = ("OPTIONS", "PENGATURAN"),
        ["hub.leaderboards"]       = ("LEADERBOARDS", "PAPAN SKOR"),
        ["hub.achievements"]       = ("ACHIEVEMENTS", "PENCAPAIAN"),
        ["hub.tournaments"]        = ("TOURNAMENTS", "TURNAMEN"),
        ["hub.credits"]            = ("CREDITS", "KREDIT"),
        ["hub.exit"]               = ("EXIT", "KELUAR"),
        ["hub.best_score"]         = ("PERSONAL BEST", "SKOR TERBAIK"),
        ["hub.players"]            = ("PLAYERS", "PEMAIN"),
        ["hub.mode"]               = ("RENDER", "GRAFIS"),
        ["hub.controls"]           = ("CONTROLS", "KONTROL"),
        ["hub.daily_mission"]      = ("DAILY MISSION", "MISI HARIAN"),
        ["hub.coins"]              = ("TOKENS", "KOIN"),
        ["hub.cabinet_bay"]        = ("LIVE CABINET BAY", "KABINET 3D LANGSUNG"),
        ["hub.catalog_count"]      = ("100 GAMES + 5 MODS · v2.1", "100 GAME + 5 MOD · v2.1"),
        ["hub.footer_keys"]        = ("[WASD] Browse  [/] Search  [N] Netplay  [P] Party  [F3] Skins  [E] Events  [O] Opt  [L] Top  [T] Trophies",
                                      "[WASD] Pilih  [/] Cari  [N] Netplay  [P] Pesta  [F3] Skin  [E] Acara  [O] Opsi  [L] Skor  [T] Trofi"),
        ["skins.title"]            = ("CABINET SKINS & DLC WORKSHOP", "KOLEKSI SKIN KABINET & DLC"),
        ["skins.equipped"]         = ("EQUIPPED", "TERPASANG"),
        ["skins.owned"]            = ("EQUIP [ENTER]", "PASANG [ENTER]"),
        ["skins.buy"]              = ("UNLOCK [ENTER]", "BUKA [ENTER]"),
        ["skins.need_tokens"]      = ("Need more Tokens — play games or tournaments!", "Koin belum cukup — mainkan game atau turnamen!"),
        ["party.banner"]           = ("PARTY GAUNTLET", "MARATON PESTA"),

        // Online Rollback Netplay (v2.0)
        ["net.title"]              = ("ONLINE ROLLBACK NETPLAY LOBBY", "LOBI NETPLAY ROLLBACK ONLINE"),
        ["net.subtitle"]           = ("GGPO-Style 120Hz Deterministic Input-Delay & Frame-Sync Arena via SignalR + Orleans",
                                      "Arena Frame-Sync & Input-Delay Deterministik 120Hz ala GGPO via SignalR + Orleans"),
        ["net.launch"]             = ("LAUNCH ROLLBACK NETPLAY [ENTER]", "MULAI NETPLAY ROLLBACK [ENTER]"),
        ["net.delay"]              = ("INPUT DELAY", "INPUT DELAY"),
        ["net.mode"]               = ("TRANSPORT", "TRANSPORT"),
        ["net.mode_live"]          = ("LIVE SIGNALR RELAY", "RELAY SIGNALR LANGSUNG"),
        ["net.mode_sim"]           = ("LOOPBACK SIM (OFFLINE)", "SIMULASI LOOPBACK"),
        ["net.arenas"]             = ("FEATURED 2P ROLLBACK ARENAS", "ARENA ROLLBACK 2P UNGGULAN"),
        ["net.footer"]             = ("[WASD/Arrows] Select Arena   [Q/E] Input Delay (0-4f)   [M] Toggle Sim/Live   [ENTER] Launch   [ESC] Back",
                                      "[WASD/Panah] Pilih Arena   [Q/E] Input Delay (0-4f)   [M] Ubah Mode   [ENTER] Mulai   [ESC] Kembali"),

        // Options additions (Phase 2-4)
        ["opt.shader_pack"]        = ("Community Shader Pack", "Paket Shader Komunitas"),
        ["opt.ui_profile"]         = ("Platform UI Profile", "Profil UI Perangkat"),
        ["opt.online_sync"]        = ("Online Live Services Sync", "Sinkron Layanan Online"),
        ["tour.title"]             = ("ESPORTS TOURNAMENTS & SEASONAL EVENTS", "TURNAMEN ESPORTS & ACARA MUSIMAN"),
        ["tour.enter"]             = ("PLAY TOURNAMENT RUN [ENTER]", "IKUTI TURNAMEN [ENTER]"),
        ["tour.season"]            = ("SEASON 01 · NEON REBIRTH CHAMPIONSHIP", "MUSIM 01 · KEJUARAAN NEON REBIRTH"),
        ["tour.matchmaking"]       = ("ONLINE MATCHMAKING LOBBY", "LOBI MATCHMAKING ONLINE"),

        // Options screen
        ["opt.title"]              = ("MACHINE OPTIONS", "PENGATURAN MESIN"),
        ["opt.input_device"]       = ("Primary Input Device", "Perangkat Kontrol Utama"),
        ["opt.input_kb"]           = ("Keyboard & Mouse (Default)", "Keyboard & Mouse (Bawaan)"),
        ["opt.input_pad"]          = ("Gamepad / Controller", "Gamepad / Stik Kontroler"),
        ["opt.key_preset"]         = ("Keyboard Layout Preset", "Tata Letak Keyboard"),
        ["opt.preset_wasd"]        = ("WASD + Space/J/K/L + Mouse", "WASD + Spasi/J/K/L + Mouse"),
        ["opt.preset_arrows"]      = ("Arrows + Z/X/C/V + Mouse", "Panah + Z/X/C/V + Mouse"),
        ["opt.language"]           = ("Interface Language", "Bahasa Antarmuka"),
        ["opt.master_vol"]         = ("Master Volume", "Volume Utama"),
        ["opt.music_vol"]          = ("Synthwave Music Volume", "Volume Musik Synthwave"),
        ["opt.sfx_vol"]            = ("Arcade SFX Volume", "Volume Efek Suara"),
        ["opt.target_fps"]         = ("Frame Rate Target", "Target Frame Rate"),
        ["opt.bloom"]              = ("HDR Bloom Glow", "Efek Cahaya HDR Bloom"),
        ["opt.crt"]                = ("Candy CRT Scanlines", "Garis Phosphor CRT"),
        ["opt.shake"]              = ("Camera Screen Shake", "Guncangan Kamera"),
        ["opt.fullscreen"]         = ("Fullscreen Mode", "Mode Layar Penuh"),
        ["opt.save"]               = ("SAVE & RETURN", "SIMPAN & KEMBALI"),
        ["opt.saved_toast"]        = ("Settings saved.", "Pengaturan disimpan."),
        ["opt.gamepad_status"]     = ("Gamepad Status", "Status Gamepad"),
        ["opt.gamepad_connected"]  = ("Connected", "Terhubung"),
        ["opt.gamepad_none"]       = ("Not detected (Keyboard/Mouse active)", "Tidak terdeteksi (Keyboard/Mouse aktif)"),
        ["opt.on"]                 = ("ENABLED", "AKTIF"),
        ["opt.off"]                = ("DISABLED", "NONAKTIF"),

        // Gameplay HUD & Overlays
        ["hud.score"]              = ("SCORE", "SKOR"),
        ["hud.high"]               = ("BEST", "TERBAIK"),
        ["hud.combo"]              = ("COMBO", "KOMBO"),
        ["hud.ultimate"]           = ("ULTIMATE", "ULTIMATE"),
        ["hud.ult_ready"]          = ("READY [E/Q]", "SIAP [E/Q]"),
        ["hud.dash"]               = ("DASH", "DASH"),
        ["hud.stage"]              = ("WAVE", "GELOMBANG"),
        ["hud.lives"]              = ("LIVES", "NYAWA"),
        ["hud.paused"]             = ("PAUSED", "JEDA"),
        ["hud.resume"]             = ("Resume Game", "Lanjutkan Game"),
        ["hud.restart"]            = ("Restart Cabinet", "Ulangi Permainan"),
        ["hud.return_hub"]         = ("Return to Arcade Hub", "Kembali ke Hub Arcade"),
        ["hud.game_over"]          = ("GAME OVER", "PERMAINAN SELESAI"),
        ["hud.victory"]            = ("STAGE CLEARED!", "MISI SELESAI!"),
        ["hud.new_record"]         = ("NEW HIGH SCORE!", "REKOR SKOR BARU!"),
        ["hud.play_again"]         = ("[ENTER] Play Again   [ESC] Hub", "[ENTER] Main Lagi   [ESC] Kembali ke Hub"),

        // Screens
        ["lb.title"]               = ("ARCADE LEADERBOARDS", "PAPAN SKOR ARCADE"),
        ["lb.global"]              = ("LOCAL & SEASONAL HALL OF FAME", "PAPAN KEHORMATAN LOKAL & MUSIMAN"),
        ["lb.rank"]                = ("RANK", "PERINGKAT"),
        ["lb.game"]                = ("GAME", "PERMAINAN"),
        ["lb.player"]              = ("PLAYER", "PEMAIN"),
        ["lb.score"]               = ("SCORE", "SKOR"),
        ["lb.grade"]               = ("RANK", "NILAI"),
        ["ach.title"]              = ("ACHIEVEMENTS & DAILY MISSIONS", "PENCAPAIAN & MISI HARIAN"),
        ["ach.unlocked"]           = ("UNLOCKED", "TERBUKA"),
        ["ach.locked"]             = ("LOCKED", "TERKUNCI"),
        ["cred.title"]             = ("ABOUT GAME MACHINE & CREDITS", "TENTANG GAME MACHINE & KREDIT"),
        ["cred.back"]              = ("[ESC / BACKSPACE] Return to Hub", "[ESC / BACKSPACE] Kembali ke Hub"),
        ["cred.footer"]            = ("[SPACE/DOWN] Fast 3x   [UP] Rewind   [P] Pause Reel   [R] Restart   [ESC] Back to Hub",
                                      "[SPASI/BAWAH] Cepat 3x   [ATAS] Mundur   [P] Jeda   [R] Ulangi   [ESC] Kembali ke Hub"),
        ["cred.about_desc"]        = ("Ultimate multi-platform modern arcade collection built from scratch with 24 gameplay engines, 3D Blender models, GGPO rollback netplay, and community modding.",
                                      "Koleksi arcade modern multi-platform lengkap yang dibangun dengan 24 engine gameplay, model 3D Blender, netplay rollback GGPO, serta ekosistem mod komunitas."),
        ["toast.screenshot"]       = ("Screenshot saved to docs/screenshots", "Screenshot tersimpan ke docs/screenshots"),
    };

    public static string T(string key)
    {
        if (Table.TryGetValue(key, out var pair))
            return Current == AppLanguage.Indonesian ? pair.Id : pair.En;
        return key;
    }

    public static string Pick(string en, string id) => Current == AppLanguage.Indonesian ? id : en;
}
