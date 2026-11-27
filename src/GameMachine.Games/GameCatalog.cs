using GameMachine.Engine;
using GameMachine.Games.Action;
using GameMachine.Games.Classic;
using GameMachine.Games.Extended;
using GameMachine.Games.ThreeD;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games;

/// <summary>
/// Master catalog registering ALL 100 original copyright-safe playable Reborn Arcade Games
/// across all 6 categories (30 Classic, 15 Beat'em Up, 15 Fighting, 15 Run &amp; Gun, 13 Racing 3D, 12 Light Gun/Rail 3D)
/// PLUS dynamically discovered community Mod Cartridges from Mods/*/mod.json!
/// </summary>
public static class GameCatalog
{
    public const int BuiltInGameCount = 100;

    public static IReadOnlyList<GameDescriptor> CreateAll(bool includeMods = true, string? customModsDir = null)
    {
        var list = new List<GameDescriptor>(110);

        AddClassicGames(list);    // 30 games
        AddBeatEmUpGames(list);   // 15 games
        AddFightingGames(list);   // 15 games
        AddRunAndGunGames(list);  // 15 games
        AddRacing3DGames(list);   // 13 games
        AddLightGun3DGames(list); // 12 games -> EXACTLY 100 BUILT-IN PLAYABLE GAMES!

        if (includeMods)
            AddCommunityMods(list, customModsDir);

        return list;
    }

    // =========================================================================
    // 1. CLASSIC ARCADE — 30 PLAYABLE GAMES
    // =========================================================================
    private static void AddClassicGames(List<GameDescriptor> list)
    {
        const string kbMove = "[WASD/Arrows] Move  [SHIFT] Dash  [E/Q] Ultimate";
        const string idMove = "[WASD/Panah] Gerak  [SHIFT] Dash  [E/Q] Ultimate";
        const string padMove = "[L-Stick/D-Pad] Move  [R1] Dash  [Y] Ultimate";
        const string pidMove = "[Stik/D-Pad] Gerak  [R1] Dash  [Y] Ultimate";

        const string kbFire = "[WASD] Move  [SPACE/LMB] Fire  [SHIFT] Dash  [E/Q] Ultimate";
        const string idFire = "[WASD] Gerak  [SPASI/Klik] Tembak  [SHIFT] Dash  [E/Q] Ultimate";
        const string padFire = "[L-Stick] Move  [A/R2] Fire  [R1] Dash  [Y] Ultimate";
        const string pidFire = "[Stik Kiri] Gerak  [A/R2] Tembak  [R1] Dash  [Y] Ultimate";

        // 1-2: Maze Chomp (bespoke Neon Muncher art!)
        list.Add(Make("neon-muncher", "Neon Muncher", "Maze Chomp Reborn", "Labirin Neon Reborn",
            "Outsmart 4 FSM cyber-ghosts across glowing corridors, phase-dash corners, and trigger Magnet Nova.",
            "Kalahkan 4 hantu siber FSM di labirin bercahaya dengan phase-dash dan Magnet Nova.",
            GameCategory.Classic, false, false, "art_neon_muncher", "arcade_cabinet", Palette.MarqueeAmber, kbMove, idMove, padMove, pidMove, d => new NeonMuncherGame(d)));
        list.Add(Make("cyber-labyrinth", "Cyber Labyrinth", "Turbo Maze DX", "Labirin Turbo DX",
            "High-voltage maze rush featuring faster pursuit grids and amplified ghost-combo multipliers.",
            "Aksi labirin berkecepatan tinggi dengan pengejaran hantu lebih agresif dan bonus kombo.",
            GameCategory.Classic, false, false, "art_neon_muncher", "arcade_coin_emblem", Palette.PhosphorMint, kbMove, idMove, padMove, pidMove, d => new NeonMuncherGame(d)));

        // 3-4: Formation Shooters
        list.Add(Make("star-vanguard", "Star Vanguard", "Galactic Formation Reborn", "Formasi Galaksi Reborn",
            "Intercept diving alien squadrons, unlock Dual-Wing firepower, and sweep lanes with Hyper Beam.",
            "Hancurkan skuadron alien menukik, aktifkan sayap ganda, dan sapu musuh dengan Hyper Beam.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.ElectricCobalt, kbFire, idFire, padFire, pidFire, d => new StarVanguardGame(d)));
        list.Add(Make("nova-armada", "Nova Armada", "Star Wing DX", "Armada Nova DX",
            "Relentless vertical starfighter defense against diving interceptor formations.",
            "Pertahanan tempur antariksa vertikal melawan formasi pencegat galaksi.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.SunsetCoral, kbFire, idFire, padFire, pidFire, d => new StarVanguardGame(d)));

        // 5-6: Newtonian Asteroids (2P Co-op)
        list.Add(Make("void-drifter", "Void Drifter", "Orbital Debris Reborn", "Asteroid Orbital Reborn",
            "Master Newtonian thruster drift against splitting crystal asteroids with 2P Co-op wingman support.",
            "Kuasai fisika dorongan antariksa melawan asteroid kristal membelah dengan ko-op 2 pemain.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.RoyalViolet, kbFire, idFire, padFire, pidFire, d => new VoidDrifterGame(d)));
        list.Add(Make("nebula-fracture", "Nebula Fracture", "Deep Space Belt 2P", "Sabuk Nebula 2P",
            "Co-op zero-gravity crystal belt clearance powered by Thruster Dash and Shield Nova.",
            "Pembersihan sabuk kristal tanpa gravitasi berdua dengan Dash dan Shield Nova.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.ElectricCobalt, kbFire, idFire, padFire, pidFire, d => new VoidDrifterGame(d)));

        // 7-8: Highway & River Hopper
        list.Add(Make("skyline-crossing", "Skyline Crossing", "Hyperway Hopper Reborn", "Penyeberang Neon Reborn",
            "Leap across neon hover-traffic and plasma river logs to dock all 5 bays with Chrono-Slow.",
            "Lompati lalu lintas neon dan rakit sungai plasma menuju 5 dermaga dengan Chrono-Slow.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.PhosphorMint, kbMove, idMove, padMove, pidMove, d => new SkylineCrossingGame(d)));
        list.Add(Make("cyber-harbor-hop", "Cyber Harbor Hop", "Midnight Crossing DX", "Lintas Pelabuhan DX",
            "Rush across express maglev lanes and glowing harbor barges to secure every terminal.",
            "Seberangi jalur maglev cepat dan tongkang pelabuhan bercahaya menuju setiap terminal.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.MarqueeAmber, kbMove, idMove, padMove, pidMove, d => new SkylineCrossingGame(d)));

        // 9-10: Girder Climber
        list.Add(Make("iron-girder", "Iron Girder", "Skycrane Climb Reborn", "Panjat Baja Reborn",
            "Climb steel ladders, vault rolling hazard barrels, and crush everything with Overdrive Hammer.",
            "Panjat tangga baja, lompati tong listrik bergulir, dan aktifkan Palu Overdrive ke puncak.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.CandyRed, kbFire, idFire, padFire, pidFire, d => new IronGirderGame(d)));
        list.Add(Make("skyforge-tower", "Skyforge Tower", "High-Rise Ascent", "Menara Besi Reborn",
            "Scale towering neon steel scaffolding while dodging electrified foundry drums.",
            "Panjat perancah baja neon sambil menghindari drum listrik dari puncak menara.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.SunsetCoral, kbFire, idFire, padFire, pidFire, d => new IronGirderGame(d)));

        // 11-12: Orbital Missile Defense
        list.Add(Make("aegis-citadel", "Aegis Citadel", "Orbital Defense Reborn", "Pertahanan Orbital Reborn",
            "Aim interceptor batteries with mouse or stick to trigger chain blast combos and defend 6 neon cities.",
            "Bidik baterai pencegat dengan mouse/stik untuk ledakan berantai melindungi 6 kota neon.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.ElectricCobalt,
            "[MOUSE] Aim  [LMB/SPACE] Interceptor  [SHIFT] Triple Salvo  [E/Q] EMP",
            "[MOUSE] Bidik  [Klik/SPASI] Rudal  [SHIFT] Tembak 3x  [E/Q] EMP",
            "[R-Stick] Aim  [A/R2] Fire  [R1] Triple Salvo  [Y] EMP",
            "[Stik Kanan] Bidik  [A/R2] Tembak  [R1] Tembak 3x  [Y] EMP",
            d => new AegisCitadelGame(d)));
        list.Add(Make("starshield-battery", "Starshield Battery", "Dome Interceptor DX", "Perisai Bintang DX",
            "High-tempo planetary shield interception against orbital MIRV barrages.",
            "Pertahanan kubah planet berkecepatan tinggi melawan rentetan rudal orbital.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.PhosphorMint,
            "[MOUSE] Aim  [LMB/SPACE] Interceptor  [SHIFT] Triple Salvo  [E/Q] EMP",
            "[MOUSE] Bidik  [Klik/SPASI] Rudal  [SHIFT] Tembak 3x  [E/Q] EMP",
            "[R-Stick] Aim  [A/R2] Fire  [R1] Triple Salvo  [Y] EMP",
            "[Stik Kanan] Bidik  [A/R2] Tembak  [R1] Tembak 3x  [Y] EMP",
            d => new AegisCitadelGame(d)));

        // 13-14: Centipede Garden Swarm
        list.Add(Make("myriad-crawler", "Myriad Crawler", "Garden Swarm Reborn", "Kawanan Jamur Reborn",
            "Blast splitting neon centipedes through glowing mushroom fields with Chain Lightning arcs.",
            "Tembak kelabang neon yang membelah di ladang jamur bercahaya dengan Petir Berantai.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.PhosphorMint, kbFire, idFire, padFire, pidFire, d => new MyriadCrawlerGame(d)));
        list.Add(Make("neon-hive-swarm", "Neon Hive Swarm", "Spore Sector DX", "Sektor Spora DX",
            "Defend the bio-dome floor from splitting cyber-arthropod swarms.",
            "Pertahankan dasar bio-dome dari kawanan artropoda siber yang terus membelah.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.RoyalViolet, kbFire, idFire, padFire, pidFire, d => new MyriadCrawlerGame(d)));

        // 15-16: Dig Dug Subterranean
        list.Add(Make("core-burrower", "Core Burrower", "Subterranean Rush Reborn", "Penggali Inti Bumi Reborn",
            "Carve subterranean strata, crush monsters with falling boulders, and unleash Seismic Quake.",
            "Gali terowongan bawah tanah, jatuhkan batu ke atas monster, dan picu Gempa Seismik.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.SunsetCoral, kbFire, idFire, padFire, pidFire, d => new CoreBurrowerGame(d)));
        list.Add(Make("magma-excavator", "Magma Excavator", "Deep Crust Blaster", "Penggali Magma DX",
            "Tunnel through volcanic crust strata and trigger chain boulder crushes.",
            "Gali lapisan kerak vulkanik dan picu reruntuhan batu berantai.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.MarqueeAmber, kbFire, idFire, padFire, pidFire, d => new CoreBurrowerGame(d)));

        // 17-18: NEW Isometric Pyramid Hopper (Q*Bert Reborn — bespoke art!)
        list.Add(Make("prism-pyramid", "Prism Pyramid", "Isometric Cube Reborn", "Piramida Prisma Reborn",
            "Hop diagonally across a glowing 3D-illusion cube pyramid to illuminate every facet while dodging orbs.",
            "Lompat diagonal di piramida kubus isometrik untuk menyalakan semua ubin sambil menghindari bola bahaya.",
            GameCategory.Classic, false, false, "art_prism_pyramid", "arcade_coin_emblem", Palette.MarqueeAmber, kbMove, idMove, padMove, pidMove,
            d => new PyramidHopperGame(d, new PyramidTheme(Palette.AnodizedSteel, Palette.MarqueeAmber, new Color(28, 36, 62, 255), new Color(18, 22, 40, 255), Palette.SunsetCoral, Palette.CandyRed, 1.0f))));
        list.Add(Make("cyber-ziggurat", "Cyber Ziggurat", "Neon Step Matrix", "Ziggurat Siber DX",
            "High-speed emerald ziggurat tile-flipper with warp dashes and Prism Flash Ultimate.",
            "Permainan nyala ubin ziggurat zamrud cepat dengan lompatan warp dan Prism Flash.",
            GameCategory.Classic, false, false, "art_prism_pyramid", "arcade_coin_emblem", Palette.PhosphorMint, kbMove, idMove, padMove, pidMove,
            d => new PyramidHopperGame(d, new PyramidTheme(Palette.CabinetIndigo, Palette.PhosphorMint, new Color(24, 48, 56, 255), new Color(14, 28, 36, 255), Palette.ElectricCobalt, Palette.RoyalViolet, 1.25f))));

        // 19-20: NEW Culinary Stacker (BurgerTime Reborn)
        list.Add(Make("bistro-blitz", "Bistro Blitz", "Kitchen Stacker Reborn", "Dapur Kilat Reborn",
            "Walk over multi-tier burger layers to drop gourmet stacks onto chasing food-bots with Pepper Stun.",
            "Injak lapisan burger bertingkat untuk menjatuhkan tumpukan ke atas robot pengganggu.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.SunsetCoral, kbFire, idFire, padFire, pidFire,
            d => new ChefStackerGame(d, new ChefTheme(Palette.AnodizedSteel, Palette.ElectricCobalt, Palette.CandyRed, Palette.MarqueeAmber, 1.0f))));
        list.Add(Make("skyline-diner", "Skyline Diner", "Midnight Chef Rush", "Kafe Langit DX",
            "Fast-paced rooftop diner stacking action with double-speed spice dashes and Mega Order Ultimate.",
            "Aksi menyusun menu cepat di dapur atap gedung dengan dash rempah dan Mega Order.",
            GameCategory.Classic, false, false, "cat_classic", "arcade_cabinet", Palette.MarqueeAmber, kbFire, idFire, padFire, pidFire,
            d => new ChefStackerGame(d, new ChefTheme(Palette.PanelElevated, Palette.PhosphorMint, Palette.RoyalViolet, Palette.SunsetCoral, 1.2f))));

        // 21-23: NEW Neon Brick Breaker (Arkanoid / Breakout Reborn)
        list.Add(Make("photon-breaker", "Photon Breaker", "Plasma Paddle Reborn", "Pemecah Foton Reborn",
            "Deflect luminous plasma spheres with mouse or keys, trigger multi-ball splits, and unleash Laser Nova.",
            "Pantulkan bola plasma bercahaya dengan mouse/keyboard, pecah multi-bola, dan aktifkan Laser Nova.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.ElectricCobalt, kbFire, idFire, padFire, pidFire,
            d => new BrickBreakerGame(d, new BrickTheme(Palette.ElectricCobalt, Palette.MarqueeAmber, Palette.CandyRed, Palette.RoyalViolet, Palette.PhosphorMint, 490f))));
        list.Add(Make("crystal-ricochet", "Crystal Ricochet", "Prism Wall 2P", "Pantulan Kristal 2P",
            "High-velocity crystalline brick wall challenge with 2P shared-paddle overdrive.",
            "Tantangan dinding kristal kecepatan tinggi dengan mode ko-op 2 pemain.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.RoyalViolet, kbFire, idFire, padFire, pidFire,
            d => new BrickBreakerGame(d, new BrickTheme(Palette.RoyalViolet, Palette.PhosphorMint, Palette.SunsetCoral, Palette.ElectricCobalt, Palette.MarqueeAmber, 540f))));
        list.Add(Make("amber-breakout", "Amber Breakout", "Retro CRT Wall", "Breakout Amber DX",
            "Classic warm-amber arcade wall demolition with turbo spin angles.",
            "Penghancuran dinding blok klasik bernuansa kuning amber retro dengan sudut pantul cepat.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.MarqueeAmber, kbFire, idFire, padFire, pidFire,
            d => new BrickBreakerGame(d, new BrickTheme(Palette.MarqueeAmber, Palette.WarmIvory, Palette.SunsetCoral, Palette.MarqueeAmber, Palette.CandyRed, 520f))));

        // 24-25: NEW Bubble Trapper (Bubble Bobble Reborn)
        list.Add(Make("bubble-pulse", "Bubble Pulse", "Neon Trapper Reborn", "Gelembung Neon Reborn",
            "Encase patrolling arcade critters in floating plasma bubbles and dash-pop chains for huge scores.",
            "Perangkap monster arcade dalam gelembung plasma melayang lalu pecahkan berantai untuk kombo besar.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.PhosphorMint, kbFire, idFire, padFire, pidFire,
            d => new BubblePopperGame(d, new BubbleTheme(Palette.PhosphorMint, Palette.ElectricCobalt, Palette.CandyRed, Palette.MarqueeAmber, 1.0f))));
        list.Add(Make("chroma-trapper", "Chroma Trapper", "Arcade Bubbles DX", "Perangkap Kroma DX",
            "Turbo bubble-chamber platformer packed with soaring neon orbs and Bubble Storm Ultimate.",
            "Platformer ruang gelembung turbo dengan orb bercahaya dan Badai Gelembung.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.RoyalViolet, kbFire, idFire, padFire, pidFire,
            d => new BubblePopperGame(d, new BubbleTheme(Palette.RoyalViolet, Palette.MarqueeAmber, Palette.SunsetCoral, Palette.PhosphorMint, 1.2f))));

        // 26-27: NEW Cyber Sports (Windjammers / Neo-Pong Reborn)
        list.Add(Make("hyper-disc", "Hyper Disc", "Neon Court Reborn", "Cakram Hiper Reborn",
            "Blistering 1v1 cyber disc arena with curved throws, dive dashes, Super Shots, and 2P Local PvP.",
            "Arena cakram siber 1v1 berkecepatan tinggi dengan lemparan melengkung, dash, dan PvP 2 pemain.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.MarqueeAmber, kbFire, idFire, padFire, pidFire,
            d => new CyberSportsGame(d, new CyberSportsTheme(new Color(18, 28, 48, 255), Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.CandyRed, Palette.PhosphorMint, 560f))));
        list.Add(Make("neon-volley", "Neon Volley", "Turbo Court 2P", "Voli Neon 2P",
            "Supersonic neon court rally duel built for couch competition and razor-sharp reflexes.",
            "Duel reli lapangan neon supersonik yang dirancang untuk kompetisi lokal 2 pemain.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.PhosphorMint, kbFire, idFire, padFire, pidFire,
            d => new CyberSportsGame(d, new CyberSportsTheme(new Color(14, 34, 36, 255), Palette.PhosphorMint, Palette.MarqueeAmber, Palette.RoyalViolet, Palette.WarmIvory, 620f))));

        // 28-30: NEW Dungeon Bomber (Bomberman / Gauntlet Reborn)
        list.Add(Make("blast-labyrinth", "Blast Labyrinth", "Plasma Bomber Reborn", "Labirin Bom Reborn",
            "Plant timed plasma charges across destructible corridors to clear dungeon monsters with Nova Blast.",
            "Pasang bom plasma di koridor yang dapat dihancurkan untuk membasmi monster ruang bawah tanah.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.CandyRed, kbFire, idFire, padFire, pidFire,
            d => new DungeonBomberGame(d, new BomberTheme(Palette.AnodizedSteel, Palette.AmberDeep, Palette.ElectricCobalt, Palette.CandyRed, Palette.MarqueeAmber, 1.0f))));
        list.Add(Make("gauntlet-vault", "Gauntlet Vault", "Crypt Blaster 2P", "Brankas Kripta 2P",
            "Co-op dungeon raid blasting obsidian vaults and relentless spectral guardians.",
            "Penyerbuan ruang bawah tanah ko-op meledakkan brankas obsidian dan penjaga spektral.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.RoyalViolet, kbFire, idFire, padFire, pidFire,
            d => new DungeonBomberGame(d, new BomberTheme(Palette.CabinetIndigo, Palette.RoyalViolet, Palette.PhosphorMint, Palette.SunsetCoral, Palette.ElectricCobalt, 1.15f))));
        list.Add(Make("citadel-demolition", "Citadel Demolition", "Hyper Detonator DX", "Peledak Benteng DX",
            "High-tempo demolition maze where quick dashes and cross-blast chains decide survival.",
            "Labirin penghancuran tempo cepat dengan dash lincah dan ledakan silang berantai.",
            GameCategory.Classic, false, true, "cat_classic", "arcade_cabinet", Palette.SunsetCoral, kbFire, idFire, padFire, pidFire,
            d => new DungeonBomberGame(d, new BomberTheme(Palette.PanelElevated, Palette.SunsetCoral, Palette.MarqueeAmber, Palette.RoyalViolet, Palette.CandyRed, 1.25f))));
    }

    // =========================================================================
    // 2. BEAT'EM UP — 15 PLAYABLE 2.5D CO-OP BRAWLERS
    // =========================================================================
    private static void AddBeatEmUpGames(List<GameDescriptor> list)
    {
        const string kb = "[WASD] Move  [SPACE/J/LMB] Strike  [K/RMB] Jump  [SHIFT] Tackle  [E/Q] Ultimate";
        const string id = "[WASD] Gerak  [SPASI/J/Klik] Serang  [K/Klik Kanan] Lompat  [SHIFT] Serbu  [E/Q] Ultimate";
        const string pad = "[L-Stick] Move  [A] Strike  [B] Jump  [R1] Tackle  [Y] Ultimate";
        const string pid = "[Stik Kiri] Gerak  [A] Serang  [B] Lompat  [R1] Serbu  [Y] Ultimate";

        (string Id, string Title, string SubEn, string SubId, string Boss, Color Sky1, Color Sky2, Color Flr, Color H1, Color H2, Color En, Color Hv, Color Bs, bool Rain, bool Sword)[] defs =
        {
            ("metro-brawlers", "Metro Brawlers", "Final Street Reborn", "Jalanan Malam Reborn", "CYBER ENFORCER MK-IV", new(16,20,42,255), new(36,24,54,255), new(26,30,44,255), Palette.ElectricCobalt, Palette.PhosphorMint, Palette.CandyRed, Palette.SunsetCoral, Palette.RoyalViolet, true, false),
            ("dino-strikers", "Dino Strikers", "Jurassic Highway Reborn", "Jalan Raya Jura Reborn", "MECHA-REX APEX", new(46,24,34,255), new(112,48,42,255), new(44,34,32,255), Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.PhosphorMint, Palette.CandyRed, Palette.SunsetCoral, false, false),
            ("aether-blade", "Aether Blade", "Mythic Quest Reborn", "Pedang Mitos Reborn", "OBSIDIAN WYRM LORD", new(20,14,40,255), new(62,28,86,255), new(30,26,46,255), Palette.PhosphorMint, Palette.MarqueeAmber, Palette.RoyalViolet, Palette.CandyRed, Palette.MarqueeAmber, false, true),
            ("shell-vigilantes", "Shell Vigilantes", "Sewer Heroes Reborn", "Pahlawan Gorong Reborn", "SHREDDER PRIME", new(14,32,36,255), new(24,62,54,255), new(24,34,38,255), Palette.PhosphorMint, Palette.ElectricCobalt, Palette.RoyalViolet, Palette.CandyRed, Palette.MarqueeAmber, true, true),
            ("suburban-ruckus", "Suburban Ruckus", "Cartoon Avenue Brawl", "Geger Kota Kartun", "MAYOR MECH-BOT", new(26,38,68,255), new(74,56,42,255), new(36,38,48,255), Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.SunsetCoral, Palette.CandyRed, Palette.RoyalViolet, false, false),
            ("mutant-patrol", "Mutant Patrol", "Omega Squad Reborn", "Pasukan Mutan Reborn", "MAGNETO TITAN", new(24,18,48,255), new(76,26,56,255), new(28,26,44,255), Palette.MarqueeAmber, Palette.CandyRed, Palette.RoyalViolet, Palette.ElectricCobalt, Palette.CandyRed, false, false),
            ("xenohunt-squad", "Xenohunt Squad", "Hive Corridor Reborn", "Pemburu Alien Reborn", "HIVE QUEEN APEX", new(12,18,28,255), new(24,48,44,255), new(20,24,30,255), Palette.ElectricCobalt, Palette.PhosphorMint, Palette.PhosphorMint, Palette.RoyalViolet, Palette.CandyRed, true, true),
            ("neon-syndicate", "Neon Syndicate", "Streets of Rage Spirit", "Sindikat Neon Malam", "MR. ZERO CYBORG", new(14,16,38,255), new(48,22,64,255), new(24,26,40,255), Palette.CandyRed, Palette.ElectricCobalt, Palette.SunsetCoral, Palette.RoyalViolet, Palette.MarqueeAmber, true, false),
            ("iron-knuckles", "Iron Knuckles", "Steel Mill Showdown", "Tinju Pabrik Baja", "FURNACE JUGGERNAUT", new(38,20,18,255), new(92,42,24,255), new(38,32,30,255), Palette.MarqueeAmber, Palette.SunsetCoral, Palette.CandyRed, Palette.AnodizedSteel, Palette.MarqueeAmber, false, false),
            ("dragon-alley", "Dragon Alley", "Twin Martial Fury", "Lorong Naga Kembar", "SHADOW MASTER", new(22,18,38,255), new(68,28,44,255), new(34,28,36,255), Palette.ElectricCobalt, Palette.CandyRed, Palette.SunsetCoral, Palette.RoyalViolet, Palette.MarqueeAmber, false, false),
            ("cyber-dojo-brawl", "Cyber Dojo Brawl", "Midnight Shinobi Raid", "Serbuan Dojo Siber", "MECHA SHOGUN", new(18,22,46,255), new(42,30,72,255), new(26,28,44,255), Palette.WarmIvory, Palette.PhosphorMint, Palette.CandyRed, Palette.RoyalViolet, Palette.MarqueeAmber, true, true),
            ("harbor-fury", "Harbor Fury", "Container Dock Clash", "Amukan Pelabuhan", "IRON CAPTAIN", new(14,28,48,255), new(28,54,78,255), new(28,34,46,255), Palette.ElectricCobalt, Palette.MarqueeAmber, Palette.SunsetCoral, Palette.CandyRed, Palette.ElectricCobalt, true, false),
            ("valkyrie-steel", "Valkyrie Steel", "Sky Citadel Knights", "Ksatria Langit Baja", "STORM VALKYRIE", new(20,26,56,255), new(54,48,92,255), new(34,36,54,255), Palette.MarqueeAmber, Palette.WarmIvory, Palette.RoyalViolet, Palette.ElectricCobalt, Palette.SunsetCoral, false, true),
            ("shadow-ronin-crew", "Shadow Ronin Crew", "Edo Neon Uprising", "Pasukan Ronin Neon", "CRIMSON DAIMYO", new(32,14,26,255), new(82,22,38,255), new(34,24,32,255), Palette.WarmIvory, Palette.CandyRed, Palette.RoyalViolet, Palette.SunsetCoral, Palette.CandyRed, false, true),
            ("titan-brawler", "Titan Brawler", "Mecha Colony Riot", "Pemberontakan Titan", "COLOSSUS OMEGA", new(18,24,36,255), new(44,54,72,255), new(30,34,42,255), Palette.PhosphorMint, Palette.MarqueeAmber, Palette.CandyRed, Palette.ElectricCobalt, Palette.SunsetCoral, false, false)
        };

        foreach (var t in defs)
        {
            var theme = new BeatEmUpTheme(t.Boss, t.Sky1, t.Sky2, t.Flr, t.H1, t.H2, t.En, t.Hv, t.Bs, t.Rain, t.Sword);
            string artKey = t.Id == "dino-strikers" ? "art_dino_strikers" : "cat_brawler";
            string mdlKey = t.Id == "dino-strikers" ? "mecha_rex" : (t.Sword ? "cyber_samurai" : "arcade_cabinet");
            list.Add(Make(t.Id, t.Title, t.SubEn, t.SubId,
                $"2.5D arcade beat'em up featuring 4-hit combos, dash tackles, 2P Co-op, and final boss {t.Boss}.",
                $"Game baku hantam 2.5D dengan kombo 4 pukulan, dash tackle, Ko-op 2P, dan bos akhir {t.Boss}.",
                GameCategory.BeatEmUp, false, true, artKey, mdlKey, t.H1, kb, id, pad, pid,
                d => new BeatEmUpGame(d, theme)));
        }
    }

    // =========================================================================
    // 3. FIGHTING — 15 PLAYABLE FIGHTERS (10 2D + 5 TRUE 3D BLENDER ARENAS)
    // =========================================================================
    private static void AddFightingGames(List<GameDescriptor> list)
    {
        const string kb2D = "[A/D] Move/Guard  [W] Jump  [J/SPACE] Light  [K/RMB] Heavy/Special  [E/Q] EX Super";
        const string id2D = "[A/D] Gerak/Tahan  [W] Lompat  [J/SPASI] Ringan  [K/Klik Kanan] Berat  [E/Q] EX Super";
        const string pad2D = "[L-Stick] Move/Guard  [A] Light  [X/B] Heavy  [R1] Dash  [Y] EX Super";
        const string pid2D = "[Stik] Gerak/Tahan  [A] Ringan  [X/B] Berat  [R1] Dash  [Y] EX Super";

        (string Id, string Title, string SubEn, string SubId, string P1, string P2, Color Sky1, Color Sky2, Color Flr, Color C1, Color C2, bool Wep)[] f2d =
        {
            ("hyper-duelist", "Hyper Duelist", "World Warrior Reborn", "Petarung Dunia Reborn", "KENJI · SOL", "RAIDEN · ZERO", new(24,30,62,255), new(64,34,62,255), new(34,38,56,255), Palette.ElectricCobalt, Palette.CandyRed, false),
            ("king-of-titans", "King of Titans", "Team Knockout Reborn", "Raja Petarung Reborn", "KYO · FLAME", "IORI · ECLIPSE", new(34,18,46,255), new(88,36,54,255), new(36,30,44,255), Palette.MarqueeAmber, Palette.RoyalViolet, false),
            ("fury-wolves", "Fury Wolves", "South Town Legend", "Serigala Murka Reborn", "TERRY · BUSTER", "GEESE · STORM", new(20,28,54,255), new(84,48,38,255), new(38,34,42,255), Palette.CandyRed, Palette.MarqueeAmber, false),
            ("tag-fusion-clash", "Tag Fusion Clash", "Hyper Crossover Mode", "Bentrok Hiper Reborn", "NOVA · SPARK", "OMEGA · FIST", new(16,24,58,255), new(36,68,118,255), new(28,34,54,255), Palette.ElectricCobalt, Palette.SunsetCoral, false),
            ("solar-striker-vs", "Solar Striker VS", "Tournament Arcade", "Turnamen Surya VS", "SOLARIS", "UMBRA", new(38,22,28,255), new(118,62,38,255), new(40,32,36,255), Palette.MarqueeAmber, Palette.RoyalViolet, false),
            ("midnight-kicks", "Midnight Kicks", "Urban Martial Arts", "Tendangan Tengah Malam", "REN · KICK", "JADE · VORTEX", new(14,20,38,255), new(30,48,74,255), new(26,30,42,255), Palette.PhosphorMint, Palette.CandyRed, false),
            ("ronin-clash", "Ronin Clash", "Blade Honor Reborn", "Duel Katana Reborn", "AKIRA · BLADE", "KAGE · SHOGUN", new(34,16,28,255), new(92,26,38,255), new(38,28,34,255), Palette.WarmIvory, Palette.CandyRed, true),
            ("crimson-blade", "Crimson Blade", "Moonlit Katana Duel", "Pedang Merah Rembulan", "HIBIKI", "SETSUNA", new(22,12,26,255), new(74,18,34,255), new(32,22,30,255), Palette.SunsetCoral, Palette.RoyalViolet, true),
            ("aether-fencing", "Aether Fencing", "Arcane Rapier Arena", "Anggar Aether Arena", "CELESTE", "VEX · RAPIER", new(16,24,48,255), new(42,56,96,255), new(30,36,52,255), Palette.ElectricCobalt, Palette.MarqueeAmber, true),
            ("shogun-honor", "Shogun Honor", "Iron Blossom Showdown", "Kehormatan Shogun", "TAKEDA", "NOBUNAGA", new(28,20,34,255), new(84,42,46,255), new(36,28,34,255), Palette.MarqueeAmber, Palette.CandyRed, true)
        };

        foreach (var f in f2d)
        {
            var th = new ArenaFighterTheme(f.P1, f.P2, f.Sky1, f.Sky2, f.Flr, f.C1, f.C2, f.Wep);
            list.Add(Make(f.Id, f.Title, f.SubEn, f.SubId,
                $"1v1 arcade fighter featuring {f.P1} vs {f.P2}, hitstop combos, guard blocking, EX Super, and 2P/Netplay PvP.",
                $"Pertarungan 1v1 {f.P1} vs {f.P2} dengan kombo hitstop, blokir, EX Super, dan PvP 2P/Netplay.",
                GameCategory.Fighting, false, true, "cat_fighting", f.Wep ? "cyber_samurai" : "fighter_cyber", f.C1, kb2D, id2D, pad2D, pid2D,
                d => new ArenaFighterGame(d, th)));
        }

        // 5 TRUE 3D BLENDER FIGHTING ARENAS (fighter_cyber.glb & cyber_samurai.glb!)
        const string kb3D = "[WASD] 3D Ring Move  [SPACE/LMB] Punch  [RMB/K] Heavy Kick  [SHIFT] Dash  [E/Q] EX Nova";
        const string id3D = "[WASD] Gerak Arena 3D  [SPASI/Klik] Pukulan  [Klik Kanan/K] Tendang  [SHIFT] Dash  [E/Q] EX Nova";
        const string pad3D = "[L-Stick] 3D Move  [A] Punch  [X/B] Heavy Kick  [R1] Dash  [Y] EX Nova";
        const string pid3D = "[Stik Kiri] Gerak 3D  [A] Pukul  [X/B] Tendang  [R1] Dash  [Y] EX Nova";

        (string Id, string Title, string SubEn, string SubId, string P1, string P2, Color Sky, Color Ring, Color T1, Color T2, string Mdl)[] f3d =
        {
            ("poly-fighters-3d", "Poly Fighters 3D", "Iron Arena 3D Reborn", "Arena Besi 3D Reborn", "P1 · IRON STRIKER", "P2 · CRIMSON VORTEX", new(18,24,48,255), Palette.MarqueeAmber, Palette.WarmIvory, new(255,165,175,255), "fighter_cyber"),
            ("iron-fist-ring-3d", "Iron Fist Ring 3D", "Tournament Octagon 3D", "Oktagon Tinju Besi 3D", "P1 · KAZU · 3D", "P2 · JIN · APEX", new(32,18,38,255), Palette.CandyRed, new(185,220,255,255), new(255,205,150,255), "fighter_cyber"),
            ("cyber-dojo-3d", "Cyber Dojo 3D", "Neon Katana 3D Clash", "Dojo Katana 3D", "P1 · CYBER RONIN", "P2 · ZERO SHOGUN", new(14,32,42,255), Palette.PhosphorMint, Color.White, new(220,195,255,255), "cyber_samurai"),
            ("hyper-tournament-3d", "Hyper Tournament 3D", "Grand Final 3D Ring", "Final Akbar 3D", "P1 · ARIANA MK-1", "P2 · TITAN PRIME", new(24,20,54,255), Palette.ElectricCobalt, Palette.WarmIvory, new(255,180,120,255), "fighter_cyber"),
            ("apex-champion-3d", "Apex Champion 3D", "Golden Shogun Cage 3D", "Juara Shogun 3D", "P1 · GOLDEN BLADE", "P2 · SHADOW RONIN", new(38,26,20,255), Palette.MarqueeAmber, new(255,235,175,255), new(185,195,225,255), "cyber_samurai")
        };

        foreach (var f in f3d)
        {
            var th = new PolyFighter3DTheme(f.P1, f.P2, f.Sky, f.Ring, f.T1, f.T2, f.Mdl);
            list.Add(Make(f.Id, f.Title, f.SubEn, f.SubId,
                $"TRUE 3D dojo fighter using Blender {f.Mdl}.glb ({f.P1} vs {f.P2}), sidestep movement, and 2P/Netplay PvP.",
                $"Pertarungan 3D sejati dengan model Blender {f.Mdl}.glb ({f.P1} vs {f.P2}), gerak melingkar, dan PvP 2P/Netplay.",
                GameCategory.Fighting, true, true, "cat_fighting", f.Mdl, f.Ring, kb3D, id3D, pad3D, pid3D,
                d => new PolyFighters3DGame(d, th)));
        }
    }

    // =========================================================================
    // 4. RUN AND GUN — 15 PLAYABLE GAMES (6 Platform + 5 Twin-Stick + 4 Shmup)
    // =========================================================================
    private static void AddRunAndGunGames(List<GameDescriptor> list)
    {
        const string kb = "[WASD] Move/Aim  [SPACE/LMB] Fire  [K/RMB] Grenade  [SHIFT] Dash  [E/Q] Ultimate";
        const string id = "[WASD] Gerak/Bidik  [SPASI/Klik] Tembak  [K/Klik Kanan] Granat  [SHIFT] Dash  [E/Q] Ultimate";
        const string pad = "[L-Stick] Move/Aim  [A/R2] Fire  [X/B] Grenade  [R1] Dash  [Y] Ultimate";
        const string pid = "[Stik] Gerak/Bidik  [A/R2] Tembak  [X/B] Granat  [R1] Dash  [Y] Ultimate";

        // 6 Side-Scrolling Platform Run & Gun
        (string Id, string Title, string SubEn, string SubId, string Boss, Color S1, Color S2, Color G, Color H, Color E, Color B, bool Sp)[] rg =
        {
            ("chrome-commando", "Chrome Commando", "Heavy Slug Reborn", "Komando Baja Reborn", "HOVER DREADNOUGHT MK-IX", new(22,28,48,255), new(68,44,42,255), new(34,38,48,255), Palette.PhosphorMint, Palette.CandyRed, Palette.AnodizedSteel, false),
            ("vanguard-force", "Vanguard Force", "Jungle Strike Reborn", "Serbuan Rimba Reborn", "FORTRESS PLASMA CORE", new(12,34,42,255), new(26,68,56,255), new(28,44,36,255), Palette.ElectricCobalt, Palette.SunsetCoral, Palette.RoyalViolet, true),
            ("sunset-outlaws", "Sunset Outlaws", "Frontier Riders Reborn", "Koboi Senja Reborn", "IRON LOCOMOTIVE BOSS", new(52,24,28,255), new(142,68,42,255), new(56,40,34,255), Palette.MarqueeAmber, Palette.CandyRed, Palette.AmberDeep, true),
            ("iron-sluggers", "Iron Sluggers", "Desert Tank Assault", "Serangan Tank Gurun", "SAND TITAN MK-V", new(34,28,46,255), new(108,72,44,255), new(54,44,34,255), Palette.SunsetCoral, Palette.RoyalViolet, Palette.AnodizedSteel, false),
            ("plasma-marine", "Plasma Marine", "Orbital Colony Raid", "Marinir Plasma", "ALIEN MOTHERSHIP CORE", new(12,18,38,255), new(26,42,78,255), new(26,32,48,255), Palette.ElectricCobalt, Palette.PhosphorMint, Palette.RoyalViolet, true),
            ("fortress-assault", "Fortress Assault", "Citadel Siege 2P", "Serbuan Benteng 2P", "OMEGA TURRET WALL", new(24,18,34,255), new(64,26,44,255), new(34,30,42,255), Palette.MarqueeAmber, Palette.CandyRed, Palette.PanelElevated, false)
        };
        foreach (var g in rg)
        {
            var th = new RunAndGunTheme(g.Boss, g.S1, g.S2, g.G, g.H, g.E, g.B, g.Sp);
            list.Add(Make(g.Id, g.Title, g.SubEn, g.SubId,
                $"8-way side-scrolling action shooter with grenades, Spread upgrades, 2P/Netplay Co-op, and boss {g.Boss}.",
                $"Aksi tembak 8 arah dengan granat, upgrade Spread, Ko-op 2P/Netplay, dan bos {g.Boss}.",
                GameCategory.RunAndGun, false, true, "cat_rungun", "boss_dreadnought", g.H, kb, id, pad, pid,
                d => new RunAndGunGame(d, th)));
        }

        // 5 Twin-Stick 360° Arena Shooters (Shock Troopers / Robotron Reborn)
        (string Id, string Title, string SubEn, string SubId, string Boss, Color A, Color H, Color S, Color B, float Spd)[] ts =
        {
            ("shock-commandos", "Shock Commandos", "360° Squad Reborn", "Pasukan Kejut 360°", "ARMORED GUNSHIP", Palette.PhosphorMint, Palette.ElectricCobalt, Palette.CandyRed, Palette.MarqueeAmber, 1.0f),
            ("robotron-surge", "Robotron Surge", "Cyber Arena Survival", "Gelombang Robot Siber", "BRAIN CORE OMEGA", Palette.ElectricCobalt, Palette.MarqueeAmber, Palette.RoyalViolet, Palette.CandyRed, 1.15f),
            ("arena-overdrive", "Arena Overdrive", "Smash Blitz 2P", "Arena Hiper 2P", "MEGA ARENA MECH", Palette.CandyRed, Palette.PhosphorMint, Palette.SunsetCoral, Palette.RoyalViolet, 1.2f),
            ("cyber-outbreak", "Cyber Outbreak", "Bio-Dome Quarantine", "Karantina Siber", "SWARM OVERMIND", Palette.RoyalViolet, Palette.PhosphorMint, Palette.CandyRed, Palette.MarqueeAmber, 1.1f),
            ("mech-mercenaries", "Mech Mercenaries", "Tactical Arena 360°", "Tentara Mech 360°", "VALKYRIE GUNBOT", Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.SunsetCoral, Palette.CandyRed, 1.05f)
        };
        foreach (var g in ts)
        {
            var th = new TwinStickTheme(g.Boss, g.A, g.H, g.S, g.B, g.Spd);
            list.Add(Make(g.Id, g.Title, g.SubEn, g.SubId,
                $"360° twin-stick mouse-aim survival arena with Overdrive Ring Ultimate, 2P Co-op, and {g.Boss}.",
                $"Arena tembak 360° dengan bidikan mouse, Jurus Overdrive Ring, Ko-op 2P, dan bos {g.Boss}.",
                GameCategory.RunAndGun, false, true, "cat_rungun", "mech_drone", g.A, kb, id, pad, pid,
                d => new TwinStickArenaGame(d, th)));
        }

        // 4 Horizontal Space Shmups (Gradius / R-Type / Darius Reborn)
        (string Id, string Title, string SubEn, string SubId, string Boss, Color Neb, Color Sh, Color En, Color Bs, float Spd)[] hm =
        {
            ("graviton-ace", "Graviton Ace", "Option Wing Reborn", "Sayap Graviton Reborn", "CORE DREADNOUGHT", Palette.ElectricCobalt, Palette.ElectricCobalt, Palette.CandyRed, Palette.MarqueeAmber, 1.0f),
            ("rpulse-vanguard", "R-Pulse Vanguard", "Force Beam Reborn", "Sinar Foton Reborn", "BIOMECH HEART", Palette.RoyalViolet, Palette.PhosphorMint, Palette.SunsetCoral, Palette.RoyalViolet, 1.12f),
            ("darius-horizon", "Darius Horizon", "Silver Fin Cruiser", "Cakrawala Darius", "MECHA LEVIATHAN", Palette.PhosphorMint, Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.CandyRed, 1.05f),
            ("nebula-wing-dx", "Nebula Wing DX", "Hyper Horizontal Shmup", "Sayap Nebula DX", "STARFORGE TITAN", Palette.SunsetCoral, Palette.WarmIvory, Palette.RoyalViolet, Palette.MarqueeAmber, 1.2f)
        };
        foreach (var g in hm)
        {
            var th = new ShmupTheme(g.Boss, g.Neb, g.Sh, g.En, g.Bs, g.Spd);
            list.Add(Make(g.Id, g.Title, g.SubEn, g.SubId,
                $"Horizontal side-scrolling shmup with twin orbiting Option Pods, Mega Beam Ultimate, and {g.Boss}.",
                $"Shmup antariksa gulir samping dengan Option Pod mengorbit, Mega Beam, dan bos {g.Boss}.",
                GameCategory.RunAndGun, false, true, "cat_rungun", "starfighter_3d", g.Neb, kb, id, pad, pid,
                d => new HorizontalShmupGame(d, th)));
        }
    }

    // =========================================================================
    // 5. RACING 3D — 13 TRUE 3D BLENDER RACERS (Supercar, GT, Rally 4x4)
    // =========================================================================
    private static void AddRacing3DGames(List<GameDescriptor> list)
    {
        const string kb = "[A/D] Steer  [S/RMB] Brake  [SHIFT] Turbo Boost  [E/Q] Nitro Overdrive";
        const string id = "[A/D] Kemudi  [S/Klik Kanan] Rem  [SHIFT] Turbo Boost  [E/Q] Nitro Overdrive";
        const string pad = "[L-Stick] Steer  [L2] Brake  [R1] Turbo Boost  [Y] Nitro Overdrive";
        const string pid = "[Stik Kiri] Kemudi  [L2] Rem  [R1] Turbo Boost  [Y] Nitro Overdrive";

        // 4 Retro Supercar Highway 3D (supercar_retro.glb)
        (string Id, string Title, string SubEn, string SubId, Color S1, Color S2, Color Rd, Color C1, Color C2, Color Gr, float Dist)[] sc =
        {
            ("sunset-horizon-3d", "Sunset Horizon 3D", "Coastal Drift Reborn", "Drift Pantai Senja 3D", new(26,18,58,255), new(214,84,72,255), new(30,32,46,255), Palette.CandyRed, Palette.WarmIvory, new(24,52,76,255), 2400f),
            ("miami-neon-drift-3d", "Miami Neon Drift 3D", "Palm Boulevard 3D", "Jalan Palem Neon 3D", new(20,14,48,255), new(184,52,126,255), new(28,28,44,255), Palette.PhosphorMint, Palette.WarmIvory, new(18,36,64,255), 2600f),
            ("pacific-twilight-3d", "Pacific Twilight 3D", "Ocean Expressway 3D", "Tol Pasifik Senja 3D", new(14,24,58,255), new(235,126,64,255), new(32,34,48,255), Palette.MarqueeAmber, Palette.WarmIvory, new(18,46,72,255), 2550f),
            ("midnight-express-3d", "Midnight Express 3D", "Wangan Turbo 3D", "Ekspres Tengah Malam 3D", new(10,14,28,255), new(34,46,84,255), new(24,26,38,255), Palette.ElectricCobalt, Palette.MarqueeAmber, new(14,20,34,255), 2750f)
        };
        foreach (var r in sc)
        {
            var th = new Racer3DTheme("supercar_retro", "gt_racer", r.S1, r.S2, r.Rd, r.C1, r.C2, r.Gr, true, r.Dist);
            list.Add(Make(r.Id, r.Title, r.SubEn, r.SubId,
                "TRUE 3D coastal synthwave highway racer starring Blender supercar_retro.glb, drift sparks, and Nitro Overdrive.",
                "Balapan jalan raya synthwave 3D mengendarai supercar Blender supercar_retro.glb dengan drift dan Nitro Overdrive.",
                GameCategory.Racing, true, false, "cat_racing", "supercar_retro", r.C1, kb, id, pad, pid,
                d => new ArcadeRacer3DGame(d, th)));
        }

        // 4 GT Circuit Championship 3D (gt_racer.glb)
        (string Id, string Title, string SubEn, string SubId, Color S1, Color S2, Color Rd, Color C1, Color C2, Color Gr, float Dist)[] gt =
        {
            ("apex-velocity-3d", "Apex Velocity 3D", "Oval Thunder Reborn", "Sirkuit GT 3D Reborn", new(14,24,54,255), new(34,68,118,255), new(32,36,48,255), Palette.MarqueeAmber, Palette.ElectricCobalt, new(20,48,42,255), 2800f),
            ("ridge-drift-3d", "Ridge Drift 3D", "Mountain Hairpin GP", "Sirkuit Puncak 3D", new(20,26,56,255), new(88,108,162,255), new(34,36,46,255), Palette.CandyRed, Palette.WarmIvory, new(28,46,44,255), 2700f),
            ("tokyo-bay-gp-3d", "Tokyo Bay GP 3D", "Neon Stadium Circuit", "Sirkuit Teluk Tokyo 3D", new(14,16,38,255), new(48,38,94,255), new(28,30,44,255), Palette.PhosphorMint, Palette.ElectricCobalt, new(18,26,48,255), 2900f),
            ("hyper-oval-3d", "Hyper Oval 3D", "Stock-Car Championship", "Kejuaraan Oval 3D", new(18,32,68,255), new(74,116,178,255), new(34,38,50,255), Palette.MarqueeAmber, Palette.CandyRed, new(24,58,42,255), 2650f)
        };
        foreach (var r in gt)
        {
            var th = new Racer3DTheme("gt_racer", "supercar_retro", r.S1, r.S2, r.Rd, r.C1, r.C2, r.Gr, false, r.Dist);
            list.Add(Make(r.Id, r.Title, r.SubEn, r.SubId,
                "TRUE 3D GT championship circuit racing starring Blender gt_racer.glb, stadium gantries, and slipstream boosts.",
                "Balapan sirkuit GT 3D sejati menggunakan model Blender gt_racer.glb, stadion neon, dan slipstream boost.",
                GameCategory.Racing, true, false, "cat_racing", "gt_racer", r.C1, kb, id, pad, pid,
                d => new ArcadeRacer3DGame(d, th)));
        }

        // 5 Off-Road Rally 3D (NEW Blender rally_4x4.glb!)
        (string Id, string Title, string SubEn, string SubId, Color S1, Color S2, Color Tr, Color Ter, Color Pt, Color Top, Color Dust, Color Tint, float Dist)[] rl =
        {
            ("canyon-rally-3d", "Canyon Rally 3D", "Red Rock 4x4 Reborn", "Reli Ngarai 4x4 3D", new(24,34,68,255), new(188,92,54,255), new(118,68,42,255), new(84,48,32,255), new(104,58,36,255), Palette.SunsetCoral, Palette.MarqueeAmber, Color.White, 2500f),
            ("alpine-snow-rally-3d", "Alpine Snow Rally 3D", "Glacier Drift 4x4", "Reli Salju Alpen 3D", new(18,28,54,255), new(118,148,188,255), new(156,174,196,255), new(205,220,235,255), new(68,52,42,255), Palette.PhosphorMint, Palette.WarmIvory, new(220,240,255,255), 2600f),
            ("savanna-safari-3d", "Savanna Safari 3D", "African Dirt Championship", "Reli Sabana 3D", new(26,38,62,255), new(218,146,68,255), new(134,88,44,255), new(98,84,42,255), new(88,58,34,255), Palette.PhosphorMint, Palette.MarqueeAmber, new(255,235,205,255), 2550f),
            ("baja-thunder-3d", "Baja Thunder 3D", "Desert Jump Stadium", "Reli Gurun Baja 3D", new(38,24,44,255), new(212,118,52,255), new(138,84,46,255), new(108,68,38,255), new(96,62,42,255), Palette.MarqueeAmber, Palette.SunsetCoral, new(255,215,180,255), 2700f),
            ("volcano-dirt-3d", "Volcano Dirt 3D", "Obsidian Ridge Rally", "Reli Gunung Api 3D", new(26,14,22,255), new(142,42,32,255), new(54,42,40,255), new(38,26,28,255), new(68,36,34,255), Palette.CandyRed, Palette.SunsetCoral, new(255,190,170,255), 2750f)
        };
        foreach (var r in rl)
        {
            var th = new Rally3DTheme(r.S1, r.S2, r.Tr, r.Ter, r.Pt, r.Top, r.Dust, r.Tint, r.Dist);
            list.Add(Make(r.Id, r.Title, r.SubEn, r.SubId,
                "TRUE 3D off-road rally starring Blender rally_4x4.glb with elevation jump ramps, drift dust clouds, and 4x4 Turbo.",
                "Reli off-road 3D sejati menggunakan mobil Blender rally_4x4.glb dengan lompatan bukit, debu drift, dan Turbo 4x4.",
                GameCategory.Racing, true, false, "art_canyon_rally", "rally_4x4", r.Dust, kb, id, pad, pid,
                d => new Rally3DGame(d, th)));
        }
    }

    // =========================================================================
    // 6. LIGHT GUN & RAIL 3D — 12 TRUE 3D GAMES (6 Cover Shooters + 6 Flight Rail)
    // =========================================================================
    private static void AddLightGun3DGames(List<GameDescriptor> list)
    {
        const string kbLg = "[MOUSE] Aim  [LMB] Shoot  [HOLD RMB] Cover & Reload  [SHIFT] Quick Reload  [E/Q] Freeze";
        const string idLg = "[MOUSE] Bidik  [Klik Kiri] Tembak  [TAHAN Klik Kanan] Berlindung & Isi Ulang  [E/Q] Bekukan";
        const string padLg = "[R-Stick] Aim  [R2/A] Shoot  [L2/B] Cover & Reload  [Y] Time-Freeze";
        const string pidLg = "[Stik Kanan] Bidik  [R2/A] Tembak  [L2/B] Berlindung & Isi Ulang  [Y] Bekukan";

        // 6 Cover-and-Reload Light Gun 3D (Blender mech_drone.glb)
        (string Id, string Title, string SubEn, string SubId, string Boss, Color Cor, Color Acc, Color En, Color Bs)[] lg =
        {
            ("crisis-protocol-3d", "Crisis Protocol 3D", "Tactical Rail Reborn", "Tembak Taktis 3D Reborn", "SENTINEL MECH PRIME", new(22,32,58,255), Palette.ElectricCobalt, Palette.WarmIvory, Palette.MarqueeAmber),
            ("crypt-vanguard-3d", "Crypt Vanguard 3D", "Nightmare Rail Reborn", "Benteng Mistis 3D Reborn", "PHANTOM REAPER MK-X", new(38,16,48,255), Palette.RoyalViolet, Palette.PhosphorMint, Palette.CandyRed),
            ("virtua-enforcer-3d", "Virtua Enforcer 3D", "Metro Precinct Squad", "Polisi Siber 3D", "SYNDICATE GUNSHIP", new(18,28,52,255), Palette.MarqueeAmber, Palette.ElectricCobalt, Palette.CandyRed),
            ("biolab-breach-3d", "Bio-Lab Breach 3D", "Containment Rail 3D", "Kebocoran Lab 3D", "BIO-MECH HYDRA", new(14,38,36,255), Palette.PhosphorMint, Palette.PhosphorMint, Palette.SunsetCoral),
            ("cyber-vault-heist-3d", "Cyber Vault Heist 3D", "Bank Security Ops 3D", "Operasi Brankas 3D", "VAULT GUARDIAN MK-8", new(28,24,46,255), Palette.SunsetCoral, Palette.WarmIvory, Palette.MarqueeAmber),
            ("neon-precinct-3d", "Neon Precinct 3D", "Midnight Siege Rail 3D", "Pengepungan Neon 3D", "APEX TURRET LORD", new(16,18,40,255), Palette.CandyRed, Palette.SunsetCoral, Palette.MarqueeAmber)
        };
        foreach (var g in lg)
        {
            var th = new LightGun3DTheme(g.Boss, g.Cor, g.Acc, g.En, g.Bs);
            list.Add(Make(g.Id, g.Title, g.SubEn, g.SubId,
                $"TRUE 3D cover-and-reload rail shooter using Blender mech_drone.glb, critical weakpoints, and boss {g.Boss}.",
                $"Game tembak rail 3D dengan sistem berlindung & isi ulang melawan mech 3D Blender dan bos {g.Boss}.",
                GameCategory.LightGun, true, false, "cat_lightgun", "mech_drone", g.Acc, kbLg, idLg, padLg, pidLg,
                d => new LightGun3DGame(d, th)));
        }

        // 6 TRUE 3D Rail Flight Combat (NEW Blender starfighter_3d.glb!)
        const string kbFly = "[WASD] Bank/Dive  [SPACE/LMB] Twin Lasers  [SHIFT] Barrel Roll  [E/Q] Homing Salvo";
        const string idFly = "[WASD] Manuver  [SPASI/Klik] Laser Kembar  [SHIFT] Putar Barrel  [E/Q] Rudal Kunci";
        const string padFly = "[L-Stick] Fly  [A/R2] Lasers  [R1] Barrel Roll  [Y] Homing Salvo";
        const string pidFly = "[Stik Kiri] Terbang  [A/R2] Laser  [R1] Putar Barrel  [Y] Rudal Kunci";

        (string Id, string Title, string SubEn, string SubId, Color S1, Color S2, Color Tr, Color Ar, Color Jet, Color En, float Spd)[] fl =
        {
            ("afterburn-strike-3d", "Afterburn Strike 3D", "Supersonic Canyon 3D", "Jet Tempur Ngarai 3D", new(18,24,56,255), new(184,74,62,255), new(36,28,38,255), Palette.MarqueeAmber, Color.White, Palette.WarmIvory, 1.0f),
            ("space-harrier-3d", "Hyper Harrier 3D", "Fantasy Sky Rail 3D", "Penjelajah Langit 3D", new(22,18,54,255), new(96,46,128,255), new(24,48,46,255), Palette.PhosphorMint, new(255,215,215,255), Palette.MarqueeAmber, 1.1f),
            ("canyon-viper-3d", "Canyon Viper 3D", "Desert Mach Run 3D", "Viper Ngarai Gurun 3D", new(26,32,64,255), new(214,124,58,255), new(68,42,32,255), Palette.SunsetCoral, Color.White, Palette.ElectricCobalt, 1.15f),
            ("orbital-trench-3d", "Orbital Trench 3D", "Star Station Assault 3D", "Parit Orbital 3D", new(10,14,28,255), new(24,36,68,255), new(28,32,46,255), Palette.ElectricCobalt, new(215,235,255,255), Palette.CandyRed, 1.2f),
            ("starblade-zero-3d", "Starblade Zero 3D", "Deep Sector Wing 3D", "Bilah Bintang 3D", new(14,12,34,255), new(46,26,84,255), new(24,22,42,255), Palette.RoyalViolet, Color.White, Palette.PhosphorMint, 1.15f),
            ("solar-wing-3d", "Solar Wing 3D", "Corona Interceptor 3D", "Sayap Surya 3D", new(42,18,24,255), new(224,132,48,255), new(44,28,32,255), Palette.MarqueeAmber, new(255,245,205,255), Palette.CandyRed, 1.25f)
        };
        foreach (var g in fl)
        {
            var th = new SkyStrikerTheme(g.S1, g.S2, g.Tr, g.Ar, g.Jet, g.En, g.Spd);
            list.Add(Make(g.Id, g.Title, g.SubEn, g.SubId,
                "TRUE 3D rail flight combat flying Blender starfighter_3d.glb through neon trenches with barrel rolls and homing salvos.",
                "Pertempuran terbang rail 3D mengendarai pesawat Blender starfighter_3d.glb dengan barrel roll dan rudal kunci.",
                GameCategory.LightGun, true, false, "art_afterburn_strike", "starfighter_3d", g.Ar, kbFly, idFly, padFly, pidFly,
                d => new SkyStriker3DGame(d, th)));
        }
    }

    // =========================================================================
    // COMMUNITY MOD CARTRIDGES (DISCOVERED DYNAMICALLY FROM Mods/*/mod.json)
    // =========================================================================
    private static void AddCommunityMods(List<GameDescriptor> list, string? customModsDir)
    {
        var manifests = ModLoader.DiscoverManifests(customModsDir);
        foreach (var m in manifests)
        {
            Color accent = ModLoader.ParseHex(m.AccentHex, Palette.PhosphorMint);
            string tpl = m.BaseTemplate.Trim().ToLowerInvariant();
            bool is3D = tpl is "racer3d" or "lightgun3d" or "rally3d" or "flight3d";
            string modelKey = tpl switch
            {
                "racer3d" => "gt_racer",
                "rally3d" => "rally_4x4",
                "flight3d" => "starfighter_3d",
                "lightgun3d" => "mech_drone",
                _ => "arcade_cabinet"
            };

            string descEn = $"{m.DescriptionEn} (Mod v{m.Version} by {m.Author})";
            string descId = $"{m.DescriptionId} (Mod v{m.Version} oleh {m.Author})";

            Func<GameDescriptor, IArcadeGame> builder = tpl switch
            {
                "racer3d" => d => new ArcadeRacer3DGame(d, new Racer3DTheme("gt_racer", "supercar_retro",
                    new(12, 16, 36, 255), new(42, 34, 88, 255), new(26, 28, 42, 255), accent, Palette.WarmIvory, new(16, 22, 42, 255), false, 2400f)),
                "brick" => d => new BrickBreakerGame(d, new BrickTheme(accent, Palette.MarqueeAmber, accent, Palette.ElectricCobalt, Palette.CandyRed, 520f * m.SpeedMultiplier)),
                "shmup" => d => new HorizontalShmupGame(d, new ShmupTheme(m.BossName, accent, accent, Palette.CandyRed, Palette.MarqueeAmber, m.SpeedMultiplier)),
                "lightgun3d" => d => new LightGun3DGame(d, new LightGun3DTheme(m.BossName, new(20, 26, 52, 255), accent, Palette.WarmIvory, Palette.MarqueeAmber)),
                _ => d => new TwinStickArenaGame(d, new TwinStickTheme(m.BossName, accent, accent, Palette.CandyRed, Palette.MarqueeAmber, m.SpeedMultiplier))
            };

            list.Add(Make(
                m.Id, m.Title, m.SubtitleEn, m.SubtitleId, descEn, descId,
                GameCategory.Mods, is3D, m.SupportsTwoPlayer, "cat_mods", modelKey, accent,
                "[WASD] Move/Steer  [SPACE/LMB] Action  [SHIFT] Dash  [E/Q] Ultimate",
                "[WASD] Gerak/Kemudi  [SPASI/Klik] Aksi  [SHIFT] Dash  [E/Q] Ultimate",
                "[L-Stick] Move  [A/R2] Action  [R1] Dash  [Y] Ultimate",
                "[Stik Kiri] Gerak  [A/R2] Aksi  [R1] Dash  [Y] Ultimate",
                builder));
        }
    }

    private static GameDescriptor Make(
        string id, string title, string subEn, string subId, string descEn, string descId,
        GameCategory cat, bool is3D, bool twoP, string artKey, string modelKey, Color accent,
        string kbEn, string kbId, string padEn, string padId,
        Func<GameDescriptor, IArcadeGame> builder)
    {
        GameDescriptor? desc = null;
        desc = new GameDescriptor(
            id, title, subEn, subId, descEn, descId,
            cat, is3D, twoP, artKey, modelKey, accent,
            kbEn, kbId, padEn, padId,
            () => builder(desc!));
        return desc;
    }
}
