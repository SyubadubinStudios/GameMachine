using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Neon Muncher (Maze Chomp Reborn) — Pac-Man inspired neon maze arcade game with
/// 4 FSM ghost personalities, power orbs, phase-dash, and Magnet Nova Ultimate.
/// </summary>
public sealed class NeonMuncherGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private const int Cols = 21;
    private const int Rows = 15;
    private const int Tile = 40;
    private const int OffsetX = (GameContext.Width - Cols * Tile) / 2;
    private const int OffsetY = 82;

    private static readonly string[] MazeTemplate =
    {
        "#####################",
        "#O........#........O#",
        "#.##.###..#..###.##.#",
        "#...................#",
        "#.##.#.#######.#.##.#",
        "#....#....#....#....#",
        "####.###..#..###.####",
        "#.......G.G.G.......#",
        "####.#.#######.#.####",
        "#....#....P....#....#",
        "#.##.###..#..###.##.#",
        "#..#.............#..#",
        "##.#.#.#######.#.#.##",
        "#O.......#.........O#",
        "#####################"
    };

    private enum GhostMode { Chase, Scatter, Frightened }

    private struct Ghost
    {
        public Vector2 Pos;
        public Vector2 Dir;
        public Color Color;
        public AiStateMachine<GhostMode> Fsm;
        public int Personality;
    }

    private readonly byte[,] _grid = new byte[Cols, Rows]; // 0=empty, 1=wall, 2=pellet, 3=power
    private readonly Ghost[] _ghosts = new Ghost[4];
    private Vector2 _playerPos;
    private Vector2 _playerDir = Vector2.UnitX;
    private Vector2 _desiredDir = Vector2.UnitX;
    private float _powerTimer;
    private float _invulnTimer;
    private float _mouthAnim;
    private int _pelletsRemaining;
    private readonly Random _rng = new(101);

    public NeonMuncherGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        LoadMaze(ctx.Wave);
    }

    private void LoadMaze(int wave)
    {
        _pelletsRemaining = 0;
        int gIdx = 0;
        Color[] gCols = { Palette.CandyRed, Palette.RoyalViolet, Palette.ElectricCobalt, Palette.SunsetCoral };

        for (int y = 0; y < Rows; y++)
        {
            for (int x = 0; x < Cols; x++)
            {
                char ch = MazeTemplate[y][x];
                if (ch == '#') _grid[x, y] = 1;
                else if (ch == '.') { _grid[x, y] = 2; _pelletsRemaining++; }
                else if (ch == 'O') { _grid[x, y] = 3; _pelletsRemaining++; }
                else _grid[x, y] = 0;

                if (ch == 'P')
                {
                    _playerPos = TileCenter(x, y);
                    _playerDir = Vector2.UnitX;
                    _desiredDir = Vector2.UnitX;
                }
                else if (ch == 'G' && gIdx < _ghosts.Length)
                {
                    _ghosts[gIdx] = new Ghost
                    {
                        Pos = TileCenter(x, y),
                        Dir = (gIdx & 1) == 0 ? Vector2.UnitX : -Vector2.UnitX,
                        Color = gCols[gIdx],
                        Fsm = new AiStateMachine<GhostMode>(GhostMode.Chase),
                        Personality = gIdx
                    };
                    gIdx++;
                }
            }
        }
        if (gIdx < 4)
        {
            _ghosts[3] = new Ghost
            {
                Pos = TileCenter(10, 5),
                Dir = Vector2.UnitY,
                Color = gCols[3],
                Fsm = new AiStateMachine<GhostMode>(GhostMode.Scatter),
                Personality = 3
            };
        }
        _powerTimer = 0f;
        _invulnTimer = 1.2f;
    }

    private static Vector2 TileCenter(int tx, int ty) => new(OffsetX + tx * Tile + Tile * 0.5f, OffsetY + ty * Tile + Tile * 0.5f);
    private static (int tx, int ty) WorldToTile(Vector2 p) => ((int)((p.X - OffsetX) / Tile), (int)((p.Y - OffsetY) / Tile));

    private bool IsWalkable(int tx, int ty) => tx >= 0 && tx < Cols && ty >= 0 && ty < Rows && _grid[tx, ty] != 1;

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _mouthAnim += dt * 14f;
        if (_invulnTimer > 0f) _invulnTimer -= dt;
        if (_powerTimer > 0f)
        {
            _powerTimer -= dt;
            if (_powerTimer <= 0f)
            {
                for (int i = 0; i < _ghosts.Length; i++)
                    _ghosts[i].Fsm.Transition(GhostMode.Chase);
            }
        }

        if (MathF.Abs(inp.Move.X) > MathF.Abs(inp.Move.Y) && MathF.Abs(inp.Move.X) > 0.2f)
            _desiredDir = new Vector2(MathF.Sign(inp.Move.X), 0f);
        else if (MathF.Abs(inp.Move.Y) > 0.2f)
            _desiredDir = new Vector2(0f, MathF.Sign(inp.Move.Y));

        if (inp.DashPressed && ctx.TryTriggerDash(0.22f, 1.1f))
            ctx.Particles.SpawnShockwave(_playerPos, Palette.MarqueeAmber, 52f, 0.24f, 3f);

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Magnet Nova: vacuum nearby pellets + frighten all ghosts!
            ctx.Particles.SpawnExplosion(_playerPos, Palette.MarqueeAmber, Palette.PhosphorMint, 40, 320f, 180f);
            _powerTimer = 7.0f;
            for (int i = 0; i < _ghosts.Length; i++) _ghosts[i].Fsm.Transition(GhostMode.Frightened);
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cols; x++)
                {
                    if (_grid[x, y] is 2 or 3 && Vector2.Distance(_playerPos, TileCenter(x, y)) < 210f)
                    {
                        _grid[x, y] = 0;
                        _pelletsRemaining--;
                        ctx.AddScore(50, TileCenter(x, y), false);
                    }
                }
            }
        }

        // Move player on smooth grid rails
        float spd = (ctx.DashTimer > 0f ? 320f : 195f) + ctx.Wave * 8f;
        MoveOnMaze(ref _playerPos, ref _playerDir, _desiredDir, spd, dt);
        if (ctx.DashTimer > 0f) ctx.Particles.SpawnNeonTrail(_playerPos, Palette.MarqueeAmber, 9f, 0.20f);

        // Eat pellets
        var (ptx, pty) = WorldToTile(_playerPos);
        if (ptx >= 0 && ptx < Cols && pty >= 0 && pty < Rows)
        {
            byte cell = _grid[ptx, pty];
            if (cell == 2)
            {
                _grid[ptx, pty] = 0;
                _pelletsRemaining--;
                ctx.AddScore(40, null);
                ctx.Audio.PlaySfx(SfxId.Pickup, 0.95f + (ctx.Combo % 6) * 0.06f, 0.45f);
            }
            else if (cell == 3)
            {
                _grid[ptx, pty] = 0;
                _pelletsRemaining--;
                _powerTimer = 7.5f;
                for (int i = 0; i < _ghosts.Length; i++) _ghosts[i].Fsm.Transition(GhostMode.Frightened);
                ctx.AddScore(250, _playerPos);
                ctx.Audio.PlaySfx(SfxId.PowerUp);
                ctx.Particles.SpawnShockwave(_playerPos, Palette.PhosphorMint, 110f, 0.35f, 4f);
            }
        }

        // Update Ghosts
        float gSpdBase = 132f + ctx.Wave * 10f;
        for (int i = 0; i < _ghosts.Length; i++)
        {
            ref Ghost g = ref _ghosts[i];
            g.Fsm.Tick(dt);
            float gSpd = g.Fsm.Current == GhostMode.Frightened ? gSpdBase * 0.65f : gSpdBase;

            Vector2 target = g.Fsm.Current == GhostMode.Frightened
                ? _playerPos * -1f + new Vector2(GameContext.Width, GameContext.Height)
                : g.Personality switch
                {
                    0 => _playerPos,
                    1 => _playerPos + _playerDir * 120f,
                    2 => TileCenter(1 + (i * 5) % (Cols - 2), 1 + ((int)ctx.ElapsedSeconds % (Rows - 2))),
                    _ => Vector2.Distance(g.Pos, _playerPos) > 180f ? _playerPos : TileCenter(10, 7)
                };

            MoveGhost(ref g, target, gSpd, dt);

            if (Physics2D.CircleCircle(_playerPos, 15f, g.Pos, 15f))
            {
                if (g.Fsm.Current == GhostMode.Frightened)
                {
                    ctx.AddScore(450, g.Pos);
                    ctx.Audio.PlaySfx(SfxId.Explosion, 1.25f);
                    ctx.Particles.SpawnExplosion(g.Pos, Palette.PhosphorMint, Palette.ElectricCobalt, 24, 240f, 70f);
                    g.Pos = TileCenter(10, 7);
                    g.Fsm.Transition(GhostMode.Chase);
                }
                else if (_invulnTimer <= 0f && ctx.DashTimer <= 0f)
                {
                    ctx.RegisterPlayerDamage(_playerPos);
                    _invulnTimer = 1.8f;
                    _playerPos = TileCenter(10, 9);
                }
            }
        }

        if (_pelletsRemaining <= 0)
        {
            ctx.Wave++;
            ctx.AddScore(1000, _playerPos);
            ctx.Audio.PlaySfx(SfxId.PowerUp, 1.2f);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else LoadMaze(ctx.Wave);
        }
    }

    private void MoveOnMaze(ref Vector2 pos, ref Vector2 dir, Vector2 desired, float speed, float dt)
    {
        var (tx, ty) = WorldToTile(pos);
        Vector2 center = TileCenter(tx, ty);

        // Allow instant reversal
        if (desired == -dir && desired != Vector2.Zero)
            dir = desired;

        // Turn cleanly near tile center
        if (desired != dir && desired != Vector2.Zero && Vector2.Distance(pos, center) < 9f)
        {
            int ntx = tx + (int)desired.X;
            int nty = ty + (int)desired.Y;
            if (IsWalkable(ntx, nty))
            {
                pos = center;
                dir = desired;
            }
        }

        Vector2 next = pos + dir * speed * dt;
        var (checkTx, checkTy) = WorldToTile(next + dir * 14f);
        if (IsWalkable(checkTx, checkTy))
            pos = next;
        else
            pos = center;
    }

    private void MoveGhost(ref Ghost g, Vector2 target, float speed, float dt)
    {
        var (tx, ty) = WorldToTile(g.Pos);
        Vector2 center = TileCenter(tx, ty);

        if (Vector2.Distance(g.Pos, center) < 6f)
        {
            Vector2 bestDir = g.Dir;
            float bestDist = float.MaxValue;
            ReadOnlySpan<Vector2> dirs = stackalloc Vector2[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY };
            for (int d = 0; d < dirs.Length; d++)
            {
                Vector2 cand = dirs[d];
                if (cand == -g.Dir) continue;
                int ntx = tx + (int)cand.X;
                int nty = ty + (int)cand.Y;
                if (!IsWalkable(ntx, nty)) continue;
                float dist = Vector2.DistanceSquared(TileCenter(ntx, nty), target) + (float)_rng.NextDouble() * 400f;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestDir = cand;
                }
            }
            if (bestDist == float.MaxValue) bestDir = -g.Dir;
            g.Dir = bestDir;
        }

        Vector2 next = g.Pos + g.Dir * speed * dt;
        var (nt, ny) = WorldToTile(next + g.Dir * 14f);
        if (IsWalkable(nt, ny)) g.Pos = next;
        else { g.Pos = center; g.Dir = -g.Dir; }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, Palette.ElectricCobalt);

        // Maze walls and glowing pellets
        for (int y = 0; y < Rows; y++)
        {
            for (int x = 0; x < Cols; x++)
            {
                int px = OffsetX + x * Tile;
                int py = OffsetY + y * Tile;
                byte cell = _grid[x, y];
                if (cell == 1)
                {
                    Rectangle r = new(px + 2, py + 2, Tile - 4, Tile - 4);
                    Raylib.DrawRectangleRounded(r, 0.24f, 4, Palette.AnodizedSteel);
                    Raylib.DrawRectangleRoundedLinesEx(r, 0.24f, 4, 1.8f, Palette.WithAlpha(Palette.ElectricCobalt, 185));
                }
                else if (cell == 2)
                {
                    Raylib.DrawCircle(px + Tile / 2, py + Tile / 2, 4f, Palette.MarqueeAmber);
                }
                else if (cell == 3)
                {
                    float pulse = 7.5f + 2.5f * MathF.Sin(ctx.ElapsedSeconds * 8f);
                    Raylib.DrawCircle(px + Tile / 2, py + Tile / 2, pulse + 4f, Palette.WithAlpha(Palette.PhosphorMint, 55));
                    Raylib.DrawCircle(px + Tile / 2, py + Tile / 2, pulse, Palette.PhosphorMint);
                }
            }
        }

        // Player
        if (_invulnTimer <= 0f || ((int)(ctx.ElapsedSeconds * 16f) & 1) == 0)
        {
            float baseAng = MathF.Atan2(_playerDir.Y, _playerDir.X) * (180f / MathF.PI);
            float mouth = 12f + 24f * (0.5f + 0.5f * MathF.Sin(_mouthAnim));
            Raylib.DrawCircleV(_playerPos, 18f, Palette.WithAlpha(Palette.MarqueeAmber, 55));
            Raylib.DrawCircleSector(_playerPos, 15.5f, baseAng + mouth, baseAng + 360f - mouth, 20, Palette.MarqueeAmber);
        }

        // Ghosts
        for (int i = 0; i < _ghosts.Length; i++)
        {
            ref readonly Ghost g = ref _ghosts[i];
            Color body = g.Fsm.Current == GhostMode.Frightened
                ? (_powerTimer < 2f && ((int)(ctx.ElapsedSeconds * 10f) & 1) == 0 ? Palette.WarmIvory : Palette.ElectricCobalt)
                : g.Color;
            Raylib.DrawCircleV(g.Pos - new Vector2(0, 3), 14f, body);
            Raylib.DrawRectangle((int)(g.Pos.X - 14), (int)(g.Pos.Y - 3), 28, 15, body);
            Raylib.DrawCircleV(g.Pos + new Vector2(-5, -5), 3.5f, Palette.WarmIvory);
            Raylib.DrawCircleV(g.Pos + new Vector2(5, -5), 3.5f, Palette.WarmIvory);
            Raylib.DrawCircleV(g.Pos + new Vector2(-5, -5) + g.Dir * 1.5f, 1.8f, Palette.CabinetVoid);
            Raylib.DrawCircleV(g.Pos + new Vector2(5, -5) + g.Dir * 1.5f, 1.8f, Palette.CabinetVoid);
        }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Pellets left: {_pelletsRemaining}", $"Sisa pelet: {_pelletsRemaining}");
}
