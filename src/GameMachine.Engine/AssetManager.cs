using System.Numerics;
using System.Text.Json;
using Raylib_cs;

namespace GameMachine.Engine;

public readonly record struct SpriteAnimRow(int Row, int Frames, float Fps);

public sealed class SpriteSheetInfo
{
    public Texture2D Texture { get; init; }
    public int CellWidth { get; init; } = 256;
    public int CellHeight { get; init; } = 256;
    public int BaselineY { get; init; } = 244;
    public Dictionary<string, SpriteAnimRow> States { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetState(string state, out SpriteAnimRow row) => States.TryGetValue(state, out row);
}

/// <summary>
/// Cross-platform asset manager handling bundled OFL fonts, Rodin MCP 2D art textures,
/// sprite-gen keyframe animation sheets, Blender MCP 3D GLB models, and GLSL 330 / GLES 3.0 shaders.
/// </summary>
public sealed class AssetManager : IDisposable
{
    /// <summary>
    /// Optional explicit Assets directory override (used on Android after unpacking APK assets to internal storage).
    /// </summary>
    public static string? CustomAssetsRoot { get; set; }

    public Font DisplayFont { get; private set; }
    public Font BodyFont { get; private set; }
    public Font BodyBoldFont { get; private set; }
    public Font MonoFont { get; private set; }

    public Shader PostShader { get; private set; }
    public bool HasPostShader { get; private set; }
    public Shader Lit3DShader { get; private set; }
    public bool HasLit3DShader { get; private set; }
    public int LocResolution { get; private set; } = -1;
    public int LocTime { get; private set; } = -1;
    public int LocBloom { get; private set; } = -1;
    public int LocCrt { get; private set; } = -1;
    public int LocShaderPack { get; private set; } = -1;

    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SpriteSheetInfo> _spriteSheets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Model> _models = new(StringComparer.OrdinalIgnoreCase);
    private string _assetsRoot = string.Empty;
    private bool _loaded;

    public string AssetsRoot => _assetsRoot;
    public int LoadedSpriteSheetCount => _spriteSheets.Count;

    public void LoadAll()
    {
        if (_loaded) return;
        _assetsRoot = ResolveAssetsRoot();

        DisplayFont  = LoadBundledFont("Fonts/BarlowCondensed-Bold.ttf", 56);
        BodyFont     = LoadBundledFont("Fonts/NotoSans-Regular.ttf", 30);
        BodyBoldFont = LoadBundledFont("Fonts/NotoSans-Bold.ttf", 30);
        MonoFont     = LoadBundledFont("Fonts/CascadiaMono.ttf", 28);

        LoadTexture("hub_hero",     "Sprites/Art/hub_hero.png");
        LoadTexture("cat_classic",  "Sprites/Art/cat_classic.png");
        LoadTexture("cat_brawler",  "Sprites/Art/cat_brawler.png");
        LoadTexture("cat_fighting", "Sprites/Art/cat_fighting.png");
        LoadTexture("cat_rungun",   "Sprites/Art/cat_rungun.png");
        LoadTexture("cat_racing",           "Sprites/Art/cat_racing.png");
        LoadTexture("cat_lightgun",         "Sprites/Art/cat_lightgun.png");
        LoadTexture("cat_tournaments",      "Sprites/Art/cat_tournaments.png");
        LoadTexture("cat_mods",             "Sprites/Art/cat_mods.png");
        LoadTexture("app_icon",             "Sprites/Art/app_icon.png");
        LoadTexture("art_neon_muncher",     "Sprites/Art/art_neon_muncher.png");
        LoadTexture("art_canyon_rally",     "Sprites/Art/art_canyon_rally.png");
        LoadTexture("art_afterburn_strike", "Sprites/Art/art_afterburn_strike.png");
        LoadTexture("art_prism_pyramid",    "Sprites/Art/art_prism_pyramid.png");
        LoadTexture("art_dino_strikers",    "Sprites/Art/art_dino_strikers.png");

        // High-Craft 2D Character, Enemy & Boss Sprites (transparent PNGs with Trilinear Mipmaps for crisp downscaling)
        LoadTexture("spr_brawler_hero",     "Sprites/Entities/spr_brawler_hero.png", mipmaps: true);
        LoadTexture("spr_katana_hero",      "Sprites/Entities/spr_katana_hero.png", mipmaps: true);
        LoadTexture("spr_brawler_thug",     "Sprites/Entities/spr_brawler_thug.png", mipmaps: true);
        LoadTexture("spr_brawler_boss",     "Sprites/Entities/spr_brawler_boss.png", mipmaps: true);
        LoadTexture("spr_commando_hero",    "Sprites/Entities/spr_commando_hero.png", mipmaps: true);
        LoadTexture("spr_trooper_enemy",    "Sprites/Entities/spr_trooper_enemy.png", mipmaps: true);
        LoadTexture("spr_dreadnought_boss", "Sprites/Entities/spr_dreadnought_boss.png", mipmaps: true);
        LoadTexture("spr_chef_hero",        "Sprites/Entities/spr_chef_hero.png", mipmaps: true);
        LoadTexture("spr_food_bot",         "Sprites/Entities/spr_food_bot.png", mipmaps: true);
        LoadTexture("spr_dungeon_hero",     "Sprites/Entities/spr_dungeon_hero.png", mipmaps: true);
        LoadTexture("spr_dungeon_monster",  "Sprites/Entities/spr_dungeon_monster.png", mipmaps: true);
        LoadTexture("spr_cyber_athlete",    "Sprites/Entities/spr_cyber_athlete.png", mipmaps: true);
        // Remade HD Transparent Classic Arcade Sprites (Rodin GPT Image Flare)
        LoadTexture("spr_chomper_open",     "Sprites/Entities/spr_chomper_open.png", mipmaps: true);
        LoadTexture("spr_chomper_closed",   "Sprites/Entities/spr_chomper_closed.png", mipmaps: true);
        LoadTexture("spr_cyber_ghost",      "Sprites/Entities/spr_cyber_ghost.png", mipmaps: true);
        LoadTexture("spr_starfighter",      "Sprites/Entities/spr_starfighter.png", mipmaps: true);
        LoadTexture("spr_alien_drone",      "Sprites/Entities/spr_alien_drone.png", mipmaps: true);
        LoadTexture("spr_cyber_frog",       "Sprites/Entities/spr_cyber_frog.png", mipmaps: true);
        LoadTexture("spr_hover_car",        "Sprites/Entities/spr_hover_car.png", mipmaps: true);

        // Multi-frame keyframe sprite sheets built via Rodin GPT Image Flare + sprite-gen (breathe & slice-sheet)
        LoadSpriteSheets();

        bool isMobileGl = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();
        string litVs = Path.Combine(_assetsRoot, "Shaders", isMobileGl ? "lit3d_gles3.vs" : "lit3d.vs");
        string litFs = Path.Combine(_assetsRoot, "Shaders", isMobileGl ? "lit3d_gles3.fs" : "lit3d.fs");
        if (File.Exists(litVs) && File.Exists(litFs))
        {
            Lit3DShader = Raylib.LoadShader(RlPath(litVs), RlPath(litFs));
            if (Lit3DShader.Id != 0) HasLit3DShader = true;
        }

        LoadModelAsset("arcade_cabinet",     "Models/arcade_cabinet.glb");
        LoadModelAsset("supercar_retro",     "Models/supercar_retro.glb");
        LoadModelAsset("gt_racer",           "Models/gt_racer.glb");
        LoadModelAsset("fighter_cyber",      "Models/fighter_cyber.glb");
        LoadModelAsset("mech_drone",         "Models/mech_drone.glb");
        LoadModelAsset("rally_4x4",          "Models/rally_4x4.glb");
        LoadModelAsset("starfighter_3d",     "Models/starfighter_3d.glb");
        LoadModelAsset("trophy_cup",         "Models/trophy_cup.glb");
        LoadModelAsset("cyber_samurai",      "Models/cyber_samurai.glb");
        LoadModelAsset("boss_dreadnought",   "Models/boss_dreadnought.glb");
        LoadModelAsset("mecha_rex",          "Models/mecha_rex.glb");
        LoadModelAsset("arcade_coin_emblem", "Models/arcade_coin_emblem.glb");

        // Apply official Syubadubin Game Machine window icon across Desktop OSes
        if (!isMobileGl)
        {
            string iconPath = Path.Combine(_assetsRoot, "Sprites", "Art", "app_icon.png");
            if (File.Exists(iconPath))
            {
                Image iconImg = Raylib.LoadImage(RlPath(iconPath));
                if (iconImg.Width > 0)
                {
                    Raylib.SetWindowIcon(iconImg);
                    Raylib.UnloadImage(iconImg);
                }
            }
        }

        string shaderPath = Path.Combine(_assetsRoot, "Shaders", isMobileGl ? "postprocess_gles3.fs" : "postprocess.fs");
        if (File.Exists(shaderPath))
        {
            PostShader = Raylib.LoadShader(null, RlPath(shaderPath));
            if (PostShader.Id != 0)
            {
                HasPostShader = true;
                LocResolution = Raylib.GetShaderLocation(PostShader, "resolution");
                LocTime       = Raylib.GetShaderLocation(PostShader, "time");
                LocBloom      = Raylib.GetShaderLocation(PostShader, "bloomIntensity");
                LocCrt        = Raylib.GetShaderLocation(PostShader, "crtIntensity");
                LocShaderPack = Raylib.GetShaderLocation(PostShader, "shaderPack");
            }
        }

        SpriteRenderer2D.BindAssets(this);
        _loaded = true;
    }

    public bool TryGetTexture(string key, out Texture2D tex) => _textures.TryGetValue(key, out tex);

    public bool TryGetSpriteSheet(string key, out SpriteSheetInfo sheet) => _spriteSheets.TryGetValue(key, out sheet!);

    public bool TryGetModel(string key, out Model model) => _models.TryGetValue(key, out model);

    private void LoadSpriteSheets()
    {
        string manifestPath = Path.Combine(_assetsRoot, "Sprites", "Sheets", "sheets_manifest.json");
        if (!File.Exists(manifestPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var root = doc.RootElement;
            int cellW = root.TryGetProperty("cellWidth", out var cwEl) ? cwEl.GetInt32() : 256;
            int cellH = root.TryGetProperty("cellHeight", out var chEl) ? chEl.GetInt32() : 256;
            int baseY = root.TryGetProperty("baselineY", out var byEl) ? byEl.GetInt32() : 244;
            if (!root.TryGetProperty("sheets", out var sheetsEl)) return;

            foreach (var prop in sheetsEl.EnumerateObject())
            {
                string key = prop.Name;
                var sObj = prop.Value;
                string? relFile = sObj.TryGetProperty("file", out var fEl) ? fEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(relFile)) continue;

                string full = Path.Combine(_assetsRoot, relFile.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(full)) continue;

                Texture2D tex = Raylib.LoadTexture(RlPath(full));
                if (tex.Id == 0) continue;
                Raylib.GenTextureMipmaps(ref tex);
                Raylib.SetTextureFilter(tex, TextureFilter.Trilinear);

                var states = new Dictionary<string, SpriteAnimRow>(StringComparer.OrdinalIgnoreCase);
                if (sObj.TryGetProperty("states", out var stObj))
                {
                    foreach (var st in stObj.EnumerateObject())
                    {
                        int row = st.Value.TryGetProperty("row", out var rEl) ? rEl.GetInt32() : 0;
                        int frames = st.Value.TryGetProperty("frames", out var frEl) ? frEl.GetInt32() : 4;
                        float fps = st.Value.TryGetProperty("fps", out var fpsEl) ? (float)fpsEl.GetDouble() : 8f;
                        states[st.Name] = new SpriteAnimRow(row, Math.Max(1, frames), Math.Max(1f, fps));
                    }
                }

                _spriteSheets[key] = new SpriteSheetInfo
                {
                    Texture = tex,
                    CellWidth = cellW,
                    CellHeight = cellH,
                    BaselineY = baseY,
                    States = states
                };
            }
        }
        catch { }
    }

    public void UpdatePostShaderUniforms(Vector2 resolution, float time, bool bloom, bool crt, ShaderPackId pack = ShaderPackId.CandyHdr)
    {
        if (!HasPostShader) return;
        float bloomVal = bloom ? 0.55f : 0f;
        float crtVal = crt ? 0.72f : 0f;
        int packIdx = (int)pack;
        Raylib.SetShaderValue(PostShader, LocResolution, resolution, ShaderUniformDataType.Vec2);
        Raylib.SetShaderValue(PostShader, LocTime, time, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(PostShader, LocBloom, bloomVal, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(PostShader, LocCrt, crtVal, ShaderUniformDataType.Float);
        if (LocShaderPack >= 0)
            Raylib.SetShaderValue(PostShader, LocShaderPack, packIdx, ShaderUniformDataType.Int);
    }

    private Font LoadBundledFont(string relativePath, int size)
    {
        string full = Path.Combine(_assetsRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full))
        {
            Font f = Raylib.LoadFontEx(RlPath(full), size, null, 250);
            if (f.Texture.Id != 0)
            {
                Raylib.SetTextureFilter(f.Texture, TextureFilter.Bilinear);
                return f;
            }
        }
        return Raylib.GetFontDefault();
    }

    private void LoadTexture(string key, string relativePath, bool mipmaps = false)
    {
        string full = Path.Combine(_assetsRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) return;
        Texture2D t = Raylib.LoadTexture(RlPath(full));
        if (t.Id != 0)
        {
            if (mipmaps)
            {
                Raylib.GenTextureMipmaps(ref t);
                Raylib.SetTextureFilter(t, TextureFilter.Trilinear);
            }
            else
            {
                Raylib.SetTextureFilter(t, TextureFilter.Bilinear);
            }
            _textures[key] = t;
        }
    }

    private unsafe void LoadModelAsset(string key, string relativePath)
    {
        string full = Path.Combine(_assetsRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) return;
        Model m = Raylib.LoadModel(RlPath(full));
        if (m.MeshCount > 0)
        {
            if (HasLit3DShader)
            {
                for (int i = 0; i < m.MaterialCount; i++)
                    m.Materials[i].Shader = Lit3DShader;
            }
            _models[key] = m;
        }
    }

    /// <summary>
    /// Converts an absolute asset path into the form raylib's file I/O expects on this platform.
    /// On Android, raylib maps fopen() to android_fopen(), which opens "name" from the APK
    /// assets or else "{internalDataPath}/name": absolute paths break, so the path is made
    /// relative to the app's files dir (the parent of the extracted Assets root), e.g. "Assets/Fonts/x.ttf".
    /// </summary>
    internal static string RlPath(string fullPath)
    {
        if (!OperatingSystem.IsAndroid() || string.IsNullOrWhiteSpace(CustomAssetsRoot))
            return fullPath;

        string? filesDir = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(CustomAssetsRoot));
        if (string.IsNullOrEmpty(filesDir))
            return fullPath;

        string rel = Path.GetRelativePath(filesDir, fullPath);
        return rel.StartsWith("..", StringComparison.Ordinal) ? fullPath : rel.Replace('\\', '/');
    }

    public static string ResolveAssetsRoot()
    {
        if (!string.IsNullOrWhiteSpace(CustomAssetsRoot) && Directory.Exists(CustomAssetsRoot))
            return CustomAssetsRoot;

        string candidate1 = Path.Combine(AppContext.BaseDirectory, "Assets");
        if (Directory.Exists(candidate1)) return candidate1;

        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6; i++)
        {
            string probe = Path.Combine(dir, "Assets");
            if (Directory.Exists(probe)) return probe;
            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }
        return candidate1;
    }

    public void Dispose()
    {
        if (!_loaded) return;
        SpriteRenderer2D.UnbindAssets(this);

        foreach (var t in _textures.Values) Raylib.UnloadTexture(t);
        _textures.Clear();

        foreach (var s in _spriteSheets.Values)
            if (s.Texture.Id != 0) Raylib.UnloadTexture(s.Texture);
        _spriteSheets.Clear();

        foreach (var m in _models.Values) Raylib.UnloadModel(m);
        _models.Clear();

        if (HasPostShader)
        {
            Raylib.UnloadShader(PostShader);
            HasPostShader = false;
        }
        if (HasLit3DShader)
        {
            Raylib.UnloadShader(Lit3DShader);
            HasLit3DShader = false;
        }

        if (DisplayFont.Texture.Id != Raylib.GetFontDefault().Texture.Id) Raylib.UnloadFont(DisplayFont);
        if (BodyFont.Texture.Id != Raylib.GetFontDefault().Texture.Id) Raylib.UnloadFont(BodyFont);
        if (BodyBoldFont.Texture.Id != Raylib.GetFontDefault().Texture.Id) Raylib.UnloadFont(BodyBoldFont);
        if (MonoFont.Texture.Id != Raylib.GetFontDefault().Texture.Id) Raylib.UnloadFont(MonoFont);

        _loaded = false;
    }
}
