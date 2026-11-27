using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Core Burrower (Subterranean Rush Reborn) — Dig Dug inspired subterranean digger
/// with destructible strata, pressure blaster, falling boulder crushes, and Seismic Quake Ultimate.
/// </summary>
public sealed class CoreBurrowerGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private const int Cols = 22;
    private const int Rows = 14;
    private const int Tile = 42;
    private const int Ox = (GameContext.Width - Cols * Tile) / 2;
    private const int Oy = 86;

    private struct Foe { public Vector2 Pos; public float Inflate; public bool Active; public Color Color; }
    private struct Rock { public Vector2 Pos; public bool Falling, Active; }

    private readonly bool[,] _dirt = new bool[Cols, Rows];
    private readonly Foe[] _foes = new Foe[10];
    private readonly Rock[] _rocks = new Rock[5];
    private Vector2 _pos, _facing = Vector2.UnitX;
    private float _pumpTimer, _invuln;
    private readonly Random _rng = new(606);

    public CoreBurrowerGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        LoadStrata(ctx.Wave);
    }

    private void LoadStrata(int wave)
    {
        for (int x = 0; x < Cols; x++)
            for (int y = 0; y < Rows; y++)
                _dirt[x, y] = y >= 1;

        // Carve center shaft + enemy caverns
        for (int y = 0; y <= 6; y++) _dirt[10, y] = false;
        _pos = CellCenter(10, 6);
        _invuln = 1.2f;

        int fCount = Math.Min(_foes.Length, 4 + wave * 2);
        for (int i = 0; i < _foes.Length; i++)
        {
            if (i < fCount)
            {
                int fx = (i & 1) == 0 ? _rng.Next(2, 8) : _rng.Next(13, Cols - 2);
                int fy = _rng.Next(3, Rows - 2);
                for (int dx = -1; dx <= 1; dx++) _dirt[Math.Clamp(fx + dx, 0, Cols - 1), fy] = false;
                _foes[i] = new Foe { Pos = CellCenter(fx, fy), Active = true, Color = (i & 1) == 0 ? Palette.CandyRed : Palette.PhosphorMint };
            }
            else _foes[i].Active = false;
        }

        for (int i = 0; i < _rocks.Length; i++)
        {
            int rx = 3 + i * 4;
            int ry = 2 + (i % 3) * 2;
            _rocks[i] = new Rock { Pos = CellCenter(rx, ry), Falling = false, Active = true };
        }
    }

    private static Vector2 CellCenter(int x, int y) => new(Ox + x * Tile + Tile * 0.5f, Oy + y * Tile + Tile * 0.5f);

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_invuln > 0f) _invuln -= dt;
        if (_pumpTimer > 0f) _pumpTimer -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.9f))
            ctx.Particles.SpawnShockwave(_pos, Palette.MarqueeAmber, 52f, 0.25f, 3f);

        Vector2 mv = inp.Move;
        if (MathF.Abs(mv.X) > MathF.Abs(mv.Y) && MathF.Abs(mv.X) > 0.15f)
            mv = new Vector2(MathF.Sign(mv.X), 0f);
        else if (MathF.Abs(mv.Y) > 0.15f)
            mv = new Vector2(0f, MathF.Sign(mv.Y));
        else
            mv = Vector2.Zero;

        if (mv != Vector2.Zero) _facing = mv;

        float spd = ctx.DashTimer > 0f ? 320f : 185f;
        _pos += mv * spd * dt;
        _pos.X = Math.Clamp(_pos.X, Ox + Tile * 0.5f, Ox + (Cols - 0.5f) * Tile);
        _pos.Y = Math.Clamp(_pos.Y, Oy + Tile * 0.5f, Oy + (Rows - 0.5f) * Tile);

        // Dig dirt cell
        int gx = Math.Clamp((int)((_pos.X - Ox) / Tile), 0, Cols - 1);
        int gy = Math.Clamp((int)((_pos.Y - Oy) / Tile), 0, Rows - 1);
        if (_dirt[gx, gy])
        {
            _dirt[gx, gy] = false;
            ctx.AddScore(15, null, false);
            ctx.Particles.SpawnDebris(_pos, Palette.SunsetCoral, 4, 110f);
        }

        // Pressure pump beam
        if (inp.FirePressed)
        {
            _pumpTimer = 0.20f;
            ctx.Audio.PlaySfx(SfxId.Laser, 0.85f, 0.55f);
            Vector2 beamEnd = _pos + _facing * 96f;
            for (int i = 0; i < _foes.Length; i++)
            {
                ref Foe f = ref _foes[i];
                if (!f.Active) continue;
                if (Vector2.Distance(f.Pos, Vector2.Lerp(_pos, beamEnd, 0.55f)) < 54f)
                {
                    f.Inflate += 0.42f;
                    ctx.Particles.SpawnHitSparks(f.Pos, Palette.ElectricCobalt, 8, 160f);
                    if (f.Inflate >= 1f)
                    {
                        f.Active = false;
                        ctx.AddScore(350, f.Pos);
                        ctx.Audio.PlaySfx(SfxId.Explosion, 1.15f, 0.6f);
                        ctx.Particles.SpawnExplosion(f.Pos, f.Color, Palette.MarqueeAmber, 22, 240f, 65f);
                    }
                }
            }
        }

        // Seismic Quake Ultimate
        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            ctx.Particles.SpawnShockwave(_pos, Palette.SunsetCoral, 280f, 0.45f, 7f);
            for (int i = 0; i < _foes.Length; i++)
            {
                if (_foes[i].Active && Vector2.Distance(_pos, _foes[i].Pos) < 280f)
                {
                    _foes[i].Active = false;
                    ctx.AddScore(400, _foes[i].Pos);
                    ctx.Particles.SpawnExplosion(_foes[i].Pos, Palette.MarqueeAmber, Palette.SunsetCoral, 20, 220f, 60f);
                }
            }
        }

        // Falling boulders
        for (int i = 0; i < _rocks.Length; i++)
        {
            ref Rock r = ref _rocks[i];
            if (!r.Active) continue;
            int rx = Math.Clamp((int)((r.Pos.X - Ox) / Tile), 0, Cols - 1);
            int ry = Math.Clamp((int)((r.Pos.Y - Oy) / Tile), 0, Rows - 1);
            if (!r.Falling && ry + 1 < Rows && !_dirt[rx, ry + 1])
                r.Falling = true;

            if (r.Falling)
            {
                r.Pos.Y += 320f * dt;
                for (int f = 0; f < _foes.Length; f++)
                {
                    if (_foes[f].Active && Physics2D.CircleCircle(r.Pos, 18f, _foes[f].Pos, 18f))
                    {
                        _foes[f].Active = false;
                        ctx.AddScore(750, _foes[f].Pos);
                        ctx.Particles.SpawnExplosion(_foes[f].Pos, Palette.MarqueeAmber, Palette.CandyRed, 24, 240f, 75f);
                    }
                }
                int nry = Math.Clamp((int)((r.Pos.Y + 18f - Oy) / Tile), 0, Rows - 1);
                if (nry >= Rows - 1 || (_dirt[rx, nry] && r.Pos.Y > Oy + (ry + 1) * Tile))
                {
                    r.Active = false;
                    ctx.Particles.SpawnDebris(r.Pos, Palette.MutedSlate, 12, 180f);
                    ctx.CameraFx.AddTrauma(0.35f);
                }
            }
        }

        // Move enemies toward player
        int alive = 0;
        for (int i = 0; i < _foes.Length; i++)
        {
            ref Foe f = ref _foes[i];
            if (!f.Active) continue;
            alive++;
            if (f.Inflate > 0f) { f.Inflate = MathF.Max(0f, f.Inflate - dt * 0.25f); continue; }

            Vector2 dir = Physics2D.SafeNormalize(_pos - f.Pos);
            f.Pos += dir * (82f + ctx.Wave * 14f) * dt;
            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_pos, 15f, f.Pos, 15f))
            {
                ctx.RegisterPlayerDamage(_pos);
                _invuln = 1.6f;
                _pos = CellCenter(10, 1);
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1000, _pos);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else LoadStrata(ctx.Wave);
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        // Surface sky
        Raylib.DrawRectangle(Ox, Oy, Cols * Tile, Tile, new Color(24, 48, 88, 255));

        Color[] strata = { new(92, 54, 38, 255), new(74, 42, 34, 255), new(58, 32, 36, 255), new(42, 24, 38, 255) };
        for (int x = 0; x < Cols; x++)
        {
            for (int y = 1; y < Rows; y++)
            {
                int px = Ox + x * Tile;
                int py = Oy + y * Tile;
                if (_dirt[x, y])
                {
                    Raylib.DrawRectangle(px, py, Tile, Tile, strata[Math.Min(3, y / 4)]);
                    Raylib.DrawRectangleLines(px, py, Tile, Tile, Palette.WithAlpha(Palette.CabinetVoid, 45));
                }
                else
                {
                    Raylib.DrawRectangle(px, py, Tile, Tile, new Color(18, 16, 24, 255));
                }
            }
        }

        // Boulders
        for (int i = 0; i < _rocks.Length; i++)
            if (_rocks[i].Active)
            {
                Raylib.DrawPoly(_rocks[i].Pos, 6, 17f, 15f, Palette.MutedSlate);
                Raylib.DrawPolyLinesEx(_rocks[i].Pos, 6, 17f, 15f, 2f, Palette.WarmIvory);
            }

        // Pump hose
        if (_pumpTimer > 0f)
            Raylib.DrawLineEx(_pos, _pos + _facing * 92f, 5f, Palette.ElectricCobalt);

        // Subterranean Monster Sprites (swell dynamically when pumped!)
        for (int i = 0; i < _foes.Length; i++)
        {
            if (!_foes[i].Active) continue;
            float sz = 42f + _foes[i].Inflate * 26f;
            float face = _pos.X >= _foes[i].Pos.X ? 1f : -1f;
            SpriteRenderer2D.DrawCenteredSprite(
                ctx.Assets,
                "spr_dungeon_monster",
                _foes[i].Pos,
                sizePx: sz,
                facing: face,
                accentColor: _foes[i].Color,
                time: ctx.ElapsedSeconds + i * 0.4f,
                hoverBob: true,
                hurtFlash: _foes[i].Inflate > 0.25f,
                tintStrength: 0.26f);
        }

        // Subterranean Explorer Hero Sprite
        SpriteRenderer2D.DrawCenteredSprite(
            ctx.Assets,
            "spr_dungeon_hero",
            _pos,
            sizePx: 46f,
            facing: _facing.X < -0.1f ? -1f : 1f,
            accentColor: Palette.ElectricCobalt,
            time: ctx.ElapsedSeconds,
            hoverBob: ctx.Input.P1.Move.LengthSquared() > 0.05f,
            tintStrength: 0.14f,
            showAuraRing: true);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Clear Subterranean Depth {ctx.Wave}/3", $"Bersihkan Kedalaman {ctx.Wave}/3");
}
