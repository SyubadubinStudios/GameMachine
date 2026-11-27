using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Myriad Crawler (Garden Swarm Reborn) — Centipede inspired neon mushroom blaster
/// with segmented splitting swarm AI and Chain Lightning Ultimate.
/// </summary>
public sealed class MyriadCrawlerGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private const int Cols = 28;
    private const int Rows = 16;
    private const int Cell = 38;
    private const int Ox = (GameContext.Width - Cols * Cell) / 2;
    private const int Oy = 70;

    private struct Seg { public Vector2 Pos; public float DirX; public bool Active; }
    private struct Bolt { public Vector2 Pos; public bool Active; }

    private readonly int[,] _shrooms = new int[Cols, Rows];
    private readonly Seg[] _segs = new Seg[20];
    private readonly Bolt[] _bolts = new Bolt[32];
    private Vector2 _player;
    private float _fireCd, _invuln;
    private readonly Random _rng = new(505);

    public MyriadCrawlerGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        _player = new Vector2(GameContext.Width * 0.5f, Oy + (Rows - 1) * Cell);
        _invuln = 1f;
        SeedGarden(ctx.Wave);
    }

    private void SeedGarden(int wave)
    {
        Array.Clear(_shrooms);
        Array.Clear(_bolts);
        for (int i = 0; i < 34 + wave * 6; i++)
            _shrooms[_rng.Next(1, Cols - 1), _rng.Next(1, Rows - 4)] = 3;

        int len = Math.Min(_segs.Length, 11 + wave * 2);
        for (int i = 0; i < _segs.Length; i++)
        {
            _segs[i] = new Seg
            {
                Pos = new Vector2(Ox + (12 + i) * Cell * 0.65f, Oy + Cell * 0.5f),
                DirX = -1f,
                Active = i < len
            };
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.18f, 0.85f))
            ctx.Particles.SpawnShockwave(_player, Palette.PhosphorMint, 44f, 0.22f, 3f);

        float spd = ctx.DashTimer > 0f ? 520f : 320f;
        _player.X = Math.Clamp(_player.X + inp.Move.X * spd * dt, Ox + 18f, Ox + Cols * Cell - 18f);
        _player.Y = Math.Clamp(_player.Y + inp.Move.Y * spd * dt, Oy + (Rows - 4) * Cell, Oy + Rows * Cell - 16f);

        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = 0.13f;
            for (int i = 0; i < _bolts.Length; i++)
            {
                if (_bolts[i].Active) continue;
                _bolts[i] = new Bolt { Pos = _player + new Vector2(0, -16), Active = true };
                ctx.Audio.PlaySfx(SfxId.Laser, 1.3f, 0.4f);
                break;
            }
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Chain Lightning arcs through up to 8 crawler segments!
            Vector2 prev = _player;
            int chained = 0;
            for (int i = 0; i < _segs.Length && chained < 8; i++)
            {
                if (!_segs[i].Active) continue;
                ctx.Particles.SpawnLightning(prev, _segs[i].Pos, Palette.ElectricCobalt, 0.35f);
                prev = _segs[i].Pos;
                _segs[i].Active = false;
                ctx.AddScore(220, _segs[i].Pos);
                chained++;
            }
        }

        // Update bolts
        for (int i = 0; i < _bolts.Length; i++)
        {
            ref Bolt b = ref _bolts[i];
            if (!b.Active) continue;
            b.Pos.Y -= 720f * dt;
            if (b.Pos.Y < Oy) { b.Active = false; continue; }

            int gx = (int)((b.Pos.X - Ox) / Cell);
            int gy = (int)((b.Pos.Y - Oy) / Cell);
            if (gx >= 0 && gx < Cols && gy >= 0 && gy < Rows && _shrooms[gx, gy] > 0)
            {
                _shrooms[gx, gy]--;
                b.Active = false;
                ctx.AddScore(20, null, false);
                ctx.Particles.SpawnHitSparks(b.Pos, Palette.PhosphorMint, 5, 130f);
                continue;
            }

            for (int s = 0; s < _segs.Length; s++)
            {
                if (!_segs[s].Active) continue;
                if (Physics2D.CircleCircle(b.Pos, 7f, _segs[s].Pos, 15f))
                {
                    b.Active = false;
                    _segs[s].Active = false;
                    if (gx >= 0 && gx < Cols && gy >= 0 && gy < Rows) _shrooms[gx, gy] = 3;
                    ctx.AddScore(180, _segs[s].Pos);
                    ctx.Audio.PlaySfx(SfxId.Explosion, 1.3f, 0.48f);
                    ctx.Particles.SpawnExplosion(_segs[s].Pos, Palette.CandyRed, Palette.MarqueeAmber, 14, 180f, 38f);
                    break;
                }
            }
        }

        // Update centipede segments
        float segSpd = 185f + ctx.Wave * 30f;
        int alive = 0;
        for (int i = 0; i < _segs.Length; i++)
        {
            ref Seg sg = ref _segs[i];
            if (!sg.Active) continue;
            alive++;
            sg.Pos.X += sg.DirX * segSpd * dt;

            int gx = (int)((sg.Pos.X + sg.DirX * 16f - Ox) / Cell);
            int gy = (int)((sg.Pos.Y - Oy) / Cell);
            bool hitWall = sg.Pos.X < Ox + 16f || sg.Pos.X > Ox + Cols * Cell - 16f;
            bool hitShroom = gx >= 0 && gx < Cols && gy >= 0 && gy < Rows && _shrooms[gx, gy] > 0;
            if (hitWall || hitShroom)
            {
                sg.DirX = -sg.DirX;
                sg.Pos.Y += Cell;
                if (sg.Pos.Y > Oy + (Rows - 1) * Cell) sg.Pos.Y = Oy + (Rows - 5) * Cell;
            }

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_player, 14f, sg.Pos, 15f))
            {
                ctx.RegisterPlayerDamage(_player);
                _invuln = 1.6f;
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1100, _player);
            if (ctx.Wave > 4) ctx.TriggerVictory();
            else SeedGarden(ctx.Wave);
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, Palette.PhosphorMint);
        Raylib.DrawRectangleLines(Ox, Oy, Cols * Cell, Rows * Cell, Palette.HairlineBorder);

        for (int x = 0; x < Cols; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                int hp = _shrooms[x, y];
                if (hp <= 0) continue;
                Vector2 c = new(Ox + x * Cell + Cell * 0.5f, Oy + y * Cell + Cell * 0.5f);
                float r = 7f + hp * 3f;
                Raylib.DrawCircleV(c, r, Palette.WithAlpha(Palette.PhosphorMint, (byte)(120 + hp * 40)));
                Raylib.DrawCircleV(c + new Vector2(0, 6), 5f, Palette.AnodizedSteel);
            }
        }

        for (int i = 0; i < _segs.Length; i++)
        {
            if (!_segs[i].Active) continue;
            Raylib.DrawCircleV(_segs[i].Pos, 14f, i == 0 ? Palette.MarqueeAmber : Palette.CandyRed);
            Raylib.DrawCircleLines((int)_segs[i].Pos.X, (int)_segs[i].Pos.Y, 14f, Palette.WarmIvory);
        }

        for (int i = 0; i < _bolts.Length; i++)
            if (_bolts[i].Active) Raylib.DrawRectangle((int)_bolts[i].Pos.X - 2, (int)_bolts[i].Pos.Y - 10, 4, 16, Palette.MarqueeAmber);

        Raylib.DrawTriangle(_player + new Vector2(0, -16), _player + new Vector2(-14, 12), _player + new Vector2(14, 12), Palette.ElectricCobalt);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Eliminate Swarm · Wave {ctx.Wave}/4", $"Hancurkan Kawanan · Gelombang {ctx.Wave}/4");
}
