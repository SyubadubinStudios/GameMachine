using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record BomberTheme(Color WallCol, Color BlockCol, Color HeroCol, Color FoeCol, Color BlastCol, float SpeedScale = 1f);

/// <summary>
/// Top-Down Maze Bomber &amp; Dungeon Crawler (Bomberman / Gauntlet Reborn archetype).
/// Carve destructible blocks with timed plasma bombs, trigger cross-blast chains, and clear dungeon monsters (1P/2P).
/// </summary>
public sealed class DungeonBomberGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly BomberTheme _theme;

    private const int Cols = 19, Rows = 13, Tile = 44;
    private const int Ox = (GameContext.Width - Cols * Tile) / 2;
    private const int Oy = 84;

    private struct Bomb { public int Cx, Cy; public float Timer; public bool Active; }
    private struct Monster { public Vector2 Pos, Dir; public bool Active; }

    private readonly byte[,] _map = new byte[Cols, Rows]; // 0=open, 1=solid, 2=crate
    private readonly Bomb[] _bombs = new Bomb[10];
    private readonly Monster[] _foes = new Monster[10];
    private Vector2 _pos;
    private float _invuln;
    private readonly Random _rng = new(1808);

    public DungeonBomberGame(GameDescriptor desc, BomberTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        BuildDungeon(ctx.Wave);
    }

    private void BuildDungeon(int wave)
    {
        Array.Clear(_bombs);
        Array.Clear(_foes);
        for (int x = 0; x < Cols; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                if (x == 0 || y == 0 || x == Cols - 1 || y == Rows - 1 || (x % 2 == 0 && y % 2 == 0))
                    _map[x, y] = 1;
                else if ((x <= 2 && y <= 2))
                    _map[x, y] = 0;
                else
                    _map[x, y] = _rng.NextDouble() < 0.38 ? (byte)2 : (byte)0;
            }
        }
        _pos = Center(1, 1);
        _invuln = 1.2f;

        int fc = Math.Min(_foes.Length, 4 + wave * 2);
        for (int i = 0; i < fc; i++)
        {
            int fx = _rng.Next(5, Cols - 2);
            int fy = _rng.Next(3, Rows - 2);
            if (_map[fx, fy] == 1) fx = Math.Max(1, fx - 1);
            _map[fx, fy] = 0;
            _foes[i] = new Monster { Pos = Center(fx, fy), Dir = (i & 1) == 0 ? Vector2.UnitX : Vector2.UnitY, Active = true };
        }
    }

    private static Vector2 Center(int cx, int cy) => new(Ox + cx * Tile + Tile * 0.5f, Oy + cy * Tile + Tile * 0.5f);
    private static (int cx, int cy) ToCell(Vector2 p) => (Math.Clamp((int)((p.X - Ox) / Tile), 0, Cols - 1), Math.Clamp((int)((p.Y - Oy) / Tile), 0, Rows - 1));

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_invuln > 0f) _invuln -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.9f))
            ctx.Particles.SpawnShockwave(_pos, _theme.HeroCol, 48f, 0.22f, 3f);

        float spd = (ctx.DashTimer > 0f ? 320f : 195f) * _theme.SpeedScale;
        Vector2 nextX = _pos + new Vector2(inp.Move.X * spd * dt, 0);
        var (nx, ny) = ToCell(nextX + new Vector2(MathF.Sign(inp.Move.X) * 14f, 0));
        if (_map[nx, ny] == 0) _pos.X = nextX.X;

        Vector2 nextY = _pos + new Vector2(0, inp.Move.Y * spd * dt);
        var (mx, my) = ToCell(nextY + new Vector2(0, MathF.Sign(inp.Move.Y) * 14f));
        if (_map[mx, my] == 0) _pos.Y = nextY.Y;

        if (inp.FirePressed)
        {
            var (bcx, bcy) = ToCell(_pos);
            for (int i = 0; i < _bombs.Length; i++)
            {
                if (_bombs[i].Active) continue;
                _bombs[i] = new Bomb { Cx = bcx, Cy = bcy, Timer = 1.65f, Active = true };
                ctx.Audio.PlaySfx(SfxId.Pickup, 0.8f, 0.5f);
                break;
            }
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Nova Detonation blasts nearby monsters & crates!
            ctx.Particles.SpawnExplosion(_pos, _theme.BlastCol, Palette.MarqueeAmber, 42, 300f, 220f);
            for (int i = 0; i < _foes.Length; i++)
                if (_foes[i].Active && Vector2.Distance(_pos, _foes[i].Pos) < 240f)
                { _foes[i].Active = false; ctx.AddScore(350, _foes[i].Pos); }
        }

        // Update bombs
        for (int i = 0; i < _bombs.Length; i++)
        {
            ref Bomb b = ref _bombs[i];
            if (!b.Active) continue;
            b.Timer -= dt;
            if (b.Timer <= 0f)
            {
                b.Active = false;
                Detonate(ctx, b.Cx, b.Cy);
            }
        }

        int alive = 0;
        for (int i = 0; i < _foes.Length; i++)
        {
            ref Monster f = ref _foes[i];
            if (!f.Active) continue;
            alive++;
            Vector2 np = f.Pos + f.Dir * (105f + ctx.Wave * 14f) * _theme.SpeedScale * dt;
            var (fx, fy) = ToCell(np + f.Dir * 15f);
            if (_map[fx, fy] == 0) f.Pos = np;
            else f.Dir = _rng.Next(4) switch { 0 => Vector2.UnitX, 1 => -Vector2.UnitX, 2 => Vector2.UnitY, _ => -Vector2.UnitY };

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_pos, 15f, f.Pos, 15f))
            {
                ctx.RegisterPlayerDamage(_pos);
                _invuln = 1.6f;
                _pos = Center(1, 1);
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1400, _pos);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else BuildDungeon(ctx.Wave);
        }
    }

    private void Detonate(GameContext ctx, int cx, int cy)
    {
        Vector2 orig = Center(cx, cy);
        ctx.Audio.PlaySfx(SfxId.Explosion, 1.0f, 0.7f);
        ctx.CameraFx.AddTrauma(0.35f);
        ctx.Particles.SpawnExplosion(orig, _theme.BlastCol, Palette.MarqueeAmber, 26, 250f, 110f);

        ReadOnlySpan<(int dx, int dy)> dirs = stackalloc (int, int)[] { (0,0), (1,0), (-1,0), (0,1), (0,-1) };
        foreach (var (dx, dy) in dirs)
        {
            int maxR = dx == 0 && dy == 0 ? 0 : 2;
            for (int r = 0; r <= maxR; r++)
            {
                int tx = cx + dx * r, ty = cy + dy * r;
                if (tx < 0 || tx >= Cols || ty < 0 || ty >= Rows || _map[tx, ty] == 1) break;
                Vector2 cellP = Center(tx, ty);
                ctx.Particles.SpawnHitSparks(cellP, _theme.BlastCol, 8, 170f);
                if (_map[tx, ty] == 2) { _map[tx, ty] = 0; ctx.AddScore(60, cellP); break; }
                for (int f = 0; f < _foes.Length; f++)
                    if (_foes[f].Active && Vector2.Distance(cellP, _foes[f].Pos) < 32f)
                    { _foes[f].Active = false; ctx.AddScore(320, _foes[f].Pos); }
            }
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.BlastCol);
        for (int x = 0; x < Cols; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                int px = Ox + x * Tile, py = Oy + y * Tile;
                if (_map[x, y] == 1)
                    Raylib.DrawRectangleRounded(new Rectangle(px + 2, py + 2, Tile - 4, Tile - 4), 0.18f, 4, _theme.WallCol);
                else if (_map[x, y] == 2)
                    Raylib.DrawRectangleRounded(new Rectangle(px + 4, py + 4, Tile - 8, Tile - 8), 0.2f, 4, _theme.BlockCol);
            }
        }

        for (int i = 0; i < _bombs.Length; i++)
            if (_bombs[i].Active)
            {
                Vector2 bp = Center(_bombs[i].Cx, _bombs[i].Cy);
                float pulse = 13f + 3f * MathF.Sin(ctx.ElapsedSeconds * 16f);
                Raylib.DrawCircleV(bp, pulse, Palette.CabinetVoid);
                Raylib.DrawCircleLines((int)bp.X, (int)bp.Y, pulse, _theme.BlastCol);
                Raylib.DrawCircleV(bp - new Vector2(0, 12), 4f, Palette.MarqueeAmber);
            }

        for (int i = 0; i < _foes.Length; i++)
            if (_foes[i].Active)
            {
                SpriteRenderer2D.DrawCenteredSprite(
                    ctx.Assets,
                    "spr_dungeon_monster",
                    _foes[i].Pos,
                    sizePx: 44f,
                    facing: _foes[i].Dir.X < 0f ? -1f : 1f,
                    accentColor: _theme.FoeCol,
                    time: ctx.ElapsedSeconds + i * 0.4f,
                    hoverBob: true,
                    tintStrength: 0.22f);
            }

        float heroFace = ctx.Input.P1.Move.X < -0.1f ? -1f : 1f;
        SpriteRenderer2D.DrawCenteredSprite(
            ctx.Assets,
            "spr_dungeon_hero",
            _pos,
            sizePx: 48f,
            facing: heroFace,
            accentColor: _theme.HeroCol,
            time: ctx.ElapsedSeconds,
            hoverBob: ctx.Input.P1.Move.LengthSquared() > 0.05f,
            tintStrength: 0.16f,
            showAuraRing: true);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Monsters Left: {_foes.Count(f => f.Active)} · Floor {ctx.Wave}/3", $"Sisa Monster: {_foes.Count(f => f.Active)} · Lantai {ctx.Wave}/3");
}
