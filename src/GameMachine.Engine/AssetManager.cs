using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Cross-platform asset manager handling bundled OFL fonts, Rodin MCP 2D art textures,
/// Blender MCP 3D GLB models, skeletal animations, and GLSL 330 HDR/CRT shaders.
/// </summary>
public sealed class AssetManager : IDisposable
{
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
    private readonly Dictionary<string, Model> _models = new(StringComparer.OrdinalIgnoreCase);
    private string _assetsRoot = string.Empty;
    private bool _loaded;

    public string AssetsRoot => _assetsRoot;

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

        string litVs = Path.Combine(_assetsRoot, "Shaders", "lit3d.vs");
        string litFs = Path.Combine(_assetsRoot, "Shaders", "lit3d.fs");
        if (File.Exists(litVs) && File.Exists(litFs))
        {
            Lit3DShader = Raylib.LoadShader(litVs, litFs);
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

        // Apply official Syubadubin Game Machine window icon across Windows / Linux / macOS
        string iconPath = Path.Combine(_assetsRoot, "Sprites", "Art", "app_icon.png");
        if (File.Exists(iconPath))
        {
            Image iconImg = Raylib.LoadImage(iconPath);
            if (iconImg.Width > 0)
            {
                Raylib.SetWindowIcon(iconImg);
                Raylib.UnloadImage(iconImg);
            }
        }

        string shaderPath = Path.Combine(_assetsRoot, "Shaders", "postprocess.fs");
        if (File.Exists(shaderPath))
        {
            PostShader = Raylib.LoadShader(null, shaderPath);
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

        _loaded = true;
    }

    public bool TryGetTexture(string key, out Texture2D tex) => _textures.TryGetValue(key, out tex);

    public bool TryGetModel(string key, out Model model) => _models.TryGetValue(key, out model);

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
            Font f = Raylib.LoadFontEx(full, size, null, 250);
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
        Texture2D t = Raylib.LoadTexture(full);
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
        Model m = Raylib.LoadModel(full);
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

    public static string ResolveAssetsRoot()
    {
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
        foreach (var t in _textures.Values) Raylib.UnloadTexture(t);
        _textures.Clear();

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
