using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Iron Girder (Skycrane Climb Reborn) — Donkey Kong inspired steel-girder climb with
/// rolling hazard barrels, ladders, Overdrive Hammer, and Summit Apex Mech.
/// </summary>
public sealed class IronGirderGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private struct Barrel { public Vector2 Pos, Vel; public float Spin; public bool Active; }

    private static readonly float[] FloorY = { 650f, 540f, 430f, 320f, 210f, 125f };
    private static readonly (float X, int BottomFloor)[] Ladders =
    {
        (980f, 0), (300f, 1), (920f, 2), (340f, 3), (640f, 4)
    };

    private readonly Barrel[] _barrels = new Barrel[24];
    private Vector2 _pos, _vel;
    private bool _grounded, _climbing;
    private float _hammerTimer, _spawnTimer, _invuln;

    public IronGirderGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        ResetClimb();
    }

    private void ResetClimb()
    {
        Array.Clear(_barrels);
        _pos = new Vector2(210f, FloorY[0] - 20f);
        _vel = Vector2.Zero;
        _grounded = true;
        _climbing = false;
        _hammerTimer = 0f;
        _spawnTimer = 1.1f;
        _invuln = 1.2f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_invuln > 0f) _invuln -= dt;
        if (_hammerTimer > 0f) _hammerTimer -= dt;

        // Check ladder overlap
        bool nearLadder = false;
        float ladTop = 0f, ladBot = 0f;
        for (int i = 0; i < Ladders.Length; i++)
        {
            var l = Ladders[i];
            float yBot = FloorY[l.BottomFloor];
            float yTop = FloorY[l.BottomFloor + 1];
            if (MathF.Abs(_pos.X - l.X) < 28f && _pos.Y <= yBot + 4f && _pos.Y >= yTop - 24f)
            {
                nearLadder = true;
                ladTop = yTop - 20f;
                ladBot = yBot - 20f;
                break;
            }
        }

        if (nearLadder && MathF.Abs(inp.Move.Y) > 0.25f)
        {
            _climbing = true;
            _vel = Vector2.Zero;
        }
        if (!nearLadder) _climbing = false;

        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.9f))
        {
            _vel.X = (inp.Move.X >= 0 ? 1f : -1f) * 440f;
            ctx.Particles.SpawnShockwave(_pos, Palette.MarqueeAmber, 45f, 0.22f, 3f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _hammerTimer = 7.0f;
            ctx.Particles.SpawnExplosion(_pos, Palette.MarqueeAmber, Palette.SunsetCoral, 32, 260f, 150f);
            for (int i = 0; i < _barrels.Length; i++)
            {
                if (_barrels[i].Active) { _barrels[i].Active = false; ctx.AddScore(150, _barrels[i].Pos); }
            }
        }

        if (_climbing)
        {
            _pos.Y = Math.Clamp(_pos.Y + inp.Move.Y * 210f * dt, ladTop, ladBot);
            _pos.X += inp.Move.X * 110f * dt;
            if (_pos.Y <= ladTop + 2f || _pos.Y >= ladBot - 2f) _climbing = false;
        }
        else
        {
            float spd = ctx.DashTimer > 0f ? 380f : 245f;
            _vel.X = inp.Move.X * spd;
            if (inp.JumpPressed && _grounded)
            {
                _vel.Y = -430f;
                _grounded = false;
                ctx.Audio.PlaySfx(SfxId.Jump);
            }
            _vel.Y += 1050f * dt;
            _pos += _vel * dt;
            _pos.X = Math.Clamp(_pos.X, 175f, 1105f);

            // Land on girders
            _grounded = false;
            for (int f = 0; f < FloorY.Length; f++)
            {
                float fy = FloorY[f] - 20f;
                if (_vel.Y >= 0f && _pos.Y >= fy - 8f && _pos.Y <= fy + 16f)
                {
                    _pos.Y = fy;
                    _vel.Y = 0f;
                    _grounded = true;
                    break;
                }
            }
        }

        // Spawn barrels from Summit Mech
        _spawnTimer -= dt;
        if (_spawnTimer <= 0f)
        {
            _spawnTimer = MathF.Max(0.85f, 2.0f - ctx.Wave * 0.25f);
            for (int i = 0; i < _barrels.Length; i++)
            {
                if (_barrels[i].Active) continue;
                _barrels[i] = new Barrel
                {
                    Pos = new Vector2(260f, FloorY[4] - 18f),
                    Vel = new Vector2(215f + ctx.Wave * 28f, 0f),
                    Active = true
                };
                break;
            }
        }

        // Update barrels
        for (int i = 0; i < _barrels.Length; i++)
        {
            ref Barrel b = ref _barrels[i];
            if (!b.Active) continue;
            b.Spin += dt * 9f;
            b.Vel.Y += 980f * dt;
            b.Pos += b.Vel * dt;

            for (int f = 0; f < FloorY.Length - 1; f++)
            {
                float fy = FloorY[f] - 16f;
                if (b.Vel.Y >= 0f && b.Pos.Y >= fy - 6f && b.Pos.Y <= fy + 16f)
                {
                    b.Pos.Y = fy;
                    b.Vel.Y = 0f;
                    b.Vel.X = ((f & 1) == 0 ? -1f : 1f) * (210f + ctx.Wave * 26f);
                }
            }
            if (b.Pos.X < 185f) { b.Pos.X = 185f; b.Vel.X = MathF.Abs(b.Vel.X); b.Pos.Y += 22f; }
            if (b.Pos.X > 1095f) { b.Pos.X = 1095f; b.Vel.X = -MathF.Abs(b.Vel.X); b.Pos.Y += 22f; }
            if (b.Pos.Y > GameContext.Height + 30f) { b.Active = false; continue; }

            // Jump-over bonus
            if (!_grounded && MathF.Abs(b.Pos.X - _pos.X) < 12f && _pos.Y < b.Pos.Y && b.Pos.Y - _pos.Y < 62f)
                ctx.AddScore(60, _pos - new Vector2(0, 26), true);

            if (Physics2D.CircleCircle(_pos, 16f, b.Pos, 16f))
            {
                if (_hammerTimer > 0f || ctx.DashTimer > 0f)
                {
                    b.Active = false;
                    ctx.AddScore(250, b.Pos);
                    ctx.Audio.PlaySfx(SfxId.Explosion, 1.2f, 0.6f);
                    ctx.Particles.SpawnExplosion(b.Pos, Palette.MarqueeAmber, Palette.CandyRed, 18, 220f, 50f);
                }
                else if (_invuln <= 0f)
                {
                    ctx.RegisterPlayerDamage(_pos);
                    ResetClimb();
                    break;
                }
            }
        }

        // Summit rescue goal
        if (_pos.Y <= FloorY[5] - 14f && MathF.Abs(_pos.X - 640f) < 60f)
        {
            ctx.Wave++;
            ctx.AddScore(1500, _pos);
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else ResetClimb();
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, Palette.CandyRed);

        // Steel Girders
        for (int f = 0; f < FloorY.Length; f++)
        {
            float x0 = f == 5 ? 500f : 160f;
            float w = f == 5 ? 280f : 960f;
            Raylib.DrawRectangle((int)x0, (int)FloorY[f], (int)w, 16, Palette.CandyRed);
            for (float gx = x0 + 8; gx < x0 + w - 16; gx += 28)
                Raylib.DrawLineEx(new Vector2(gx, FloorY[f]), new Vector2(gx + 16, FloorY[f] + 16), 2f, Palette.CabinetVoid);
        }

        // Ladders
        foreach (var l in Ladders)
        {
            float yTop = FloorY[l.BottomFloor + 1];
            float yBot = FloorY[l.BottomFloor];
            Raylib.DrawLineEx(new Vector2(l.X - 14, yTop), new Vector2(l.X - 14, yBot), 3.5f, Palette.ElectricCobalt);
            Raylib.DrawLineEx(new Vector2(l.X + 14, yTop), new Vector2(l.X + 14, yBot), 3.5f, Palette.ElectricCobalt);
            for (float ry = yTop + 12; ry < yBot; ry += 18)
                Raylib.DrawLineEx(new Vector2(l.X - 14, ry), new Vector2(l.X + 14, ry), 2.5f, Palette.WarmIvory);
        }

        // Summit Rescue Crystal Beacon + Towering Apex Mech Boss!
        float bPulse = 16f + 4f * MathF.Sin(ctx.ElapsedSeconds * 6f);
        Raylib.DrawCircleV(new Vector2(640f, FloorY[5] - 28f), bPulse + 8f, Palette.WithAlpha(Palette.PhosphorMint, 55));
        Raylib.DrawPoly(new Vector2(640f, FloorY[5] - 28f), 6, bPulse, ctx.ElapsedSeconds * 60f, Palette.PhosphorMint);
        Raylib.DrawPolyLinesEx(new Vector2(640f, FloorY[5] - 28f), 6, bPulse, ctx.ElapsedSeconds * 60f, 2f, Palette.WarmIvory);

        SpriteRenderer2D.DrawCharacter(
            ctx.Assets,
            "spr_brawler_boss",
            new Vector2(236f, FloorY[4]),
            heightPx: 94f,
            facing: 1f,
            accentColor: Palette.RoyalViolet,
            time: ctx.ElapsedSeconds,
            attackTimer: _spawnTimer < 0.25f ? 0.2f : 0f,
            heavyAttack: true,
            tintStrength: 0.22f);

        // Rolling Hazard Barrels
        for (int i = 0; i < _barrels.Length; i++)
        {
            if (!_barrels[i].Active) continue;
            Vector2 bp = _barrels[i].Pos;
            Raylib.DrawCircleV(bp, 16f, Palette.SunsetCoral);
            Raylib.DrawCircleLines((int)bp.X, (int)bp.Y, 16f, Palette.MarqueeAmber);
            Raylib.DrawCircleV(bp, 7f, Palette.CabinetIndigo);
            Raylib.DrawLineEx(bp - new Vector2(MathF.Cos(_barrels[i].Spin) * 13f, MathF.Sin(_barrels[i].Spin) * 13f),
                bp + new Vector2(MathF.Cos(_barrels[i].Spin) * 13f, MathF.Sin(_barrels[i].Spin) * 13f), 2.5f, Palette.WarmIvory);
        }

        // Climber Hero Sprite (always visible, shield halo during invuln)
        {
            Color c = _hammerTimer > 0f ? Palette.MarqueeAmber : Palette.ElectricCobalt;
            float face = _vel.X < -10f ? -1f : 1f;
            SpriteRenderer2D.DrawCharacter(
                ctx.Assets,
                "spr_commando_hero",
                _pos + new Vector2(0, 20f),
                heightPx: 66f,
                facing: face,
                accentColor: c,
                time: ctx.ElapsedSeconds,
                zElevation: _grounded || _climbing ? 0f : 10f,
                isMoving: MathF.Abs(_vel.X) > 15f || _climbing,
                attackTimer: _hammerTimer > 0f ? 0.18f : 0f,
                tintStrength: _hammerTimer > 0f ? 0.45f : 0.16f,
                showGroundRing: true);

            if (_hammerTimer > 0f)
                Raylib.DrawCircleLines((int)_pos.X, (int)_pos.Y, 36f, Palette.MarqueeAmber);
            else if (_invuln > 0f)
                Raylib.DrawCircleLines((int)_pos.X, (int)(_pos.Y - 14f), 32f, Palette.WithAlpha(Palette.PhosphorMint, 175));
        }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Reach the Summit Beacon · Stage {ctx.Wave}/3", $"Capai Menara Puncak · Tahap {ctx.Wave}/3");
}
