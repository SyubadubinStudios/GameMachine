using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Void Drifter (Orbital Debris Reborn) — Asteroids inspired Newtonian space drifter
/// with crystal splitting physics, 2P Co-op wingman, Thruster Dash, and Shield Nova Ultimate.
/// </summary>
public sealed class VoidDrifterGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private struct Rock { public Vector2 Pos, Vel; public float Radius, Angle, Spin; public int Tier; public bool Active; }
    private struct Shot { public Vector2 Pos, Vel; public float Life; public bool Active; }

    private readonly Rock[] _rocks = new Rock[64];
    private readonly Shot[] _shots = new Shot[64];
    private Vector2 _p1Pos, _p1Vel, _p2Pos, _p2Vel;
    private float _p1Ang, _p2Ang, _fireCd1, _fireCd2, _invuln;
    private readonly Random _rng = new(303);

    public VoidDrifterGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        _p1Pos = new Vector2(GameContext.Width * 0.45f, GameContext.Height * 0.54f);
        _p2Pos = new Vector2(GameContext.Width * 0.55f, GameContext.Height * 0.54f);
        _p1Vel = _p2Vel = Vector2.Zero;
        _p1Ang = _p2Ang = -MathF.PI * 0.5f;
        _invuln = 1.4f;
        SpawnBelt(ctx.Wave);
    }

    private void SpawnBelt(int wave)
    {
        Array.Clear(_rocks);
        Array.Clear(_shots);
        int count = Math.Min(12, 5 + wave * 2);
        for (int i = 0; i < count; i++)
        {
            float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
            Vector2 pos = new(
                GameContext.Width * 0.5f + MathF.Cos(ang) * 420f,
                GameContext.Height * 0.52f + MathF.Sin(ang) * 260f);
            SpawnRock(pos, 3, 75f + wave * 14f);
        }
    }

    private void SpawnRock(Vector2 pos, int tier, float speed)
    {
        for (int i = 0; i < _rocks.Length; i++)
        {
            if (_rocks[i].Active) continue;
            float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
            _rocks[i] = new Rock
            {
                Pos = pos,
                Vel = new Vector2(MathF.Cos(a) * speed, MathF.Sin(a) * speed),
                Radius = tier == 3 ? 42f : (tier == 2 ? 26f : 15f),
                Angle = a,
                Spin = ((float)_rng.NextDouble() - 0.5f) * 3.2f,
                Tier = tier,
                Active = true
            };
            return;
        }
    }

    private void Fire(Vector2 pos, float ang)
    {
        for (int i = 0; i < _shots.Length; i++)
        {
            if (_shots[i].Active) continue;
            Vector2 dir = new(MathF.Cos(ang), MathF.Sin(ang));
            _shots[i] = new Shot { Pos = pos + dir * 20f, Vel = dir * 640f, Life = 1.05f, Active = true };
            return;
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        if (_invuln > 0f) _invuln -= dt;
        UpdateShip(ctx, ctx.Input.P1, ref _p1Pos, ref _p1Vel, ref _p1Ang, ref _fireCd1, dt, Palette.ElectricCobalt);
        if (ctx.TwoPlayerMode)
            UpdateShip(ctx, ctx.Input.P2, ref _p2Pos, ref _p2Vel, ref _p2Ang, ref _fireCd2, dt, Palette.PhosphorMint);

        if (ctx.Input.P1.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Shield Nova clears all rocks within 290px
            ctx.Particles.SpawnExplosion(_p1Pos, Palette.ElectricCobalt, Palette.MarqueeAmber, 48, 340f, 290f);
            for (int i = 0; i < _rocks.Length; i++)
            {
                if (_rocks[i].Active && Vector2.Distance(_p1Pos, _rocks[i].Pos) < 290f)
                {
                    _rocks[i].Active = false;
                    ctx.AddScore(180, _rocks[i].Pos);
                }
            }
        }

        // Update shots
        for (int i = 0; i < _shots.Length; i++)
        {
            ref Shot s = ref _shots[i];
            if (!s.Active) continue;
            s.Life -= dt;
            if (s.Life <= 0f) { s.Active = false; continue; }
            s.Pos = Physics2D.WrapPosition(s.Pos + s.Vel * dt, 0, GameContext.Width, 56, GameContext.Height - 26);

            for (int r = 0; r < _rocks.Length; r++)
            {
                ref Rock rk = ref _rocks[r];
                if (!rk.Active) continue;
                if (Physics2D.CircleCircle(s.Pos, 5f, rk.Pos, rk.Radius))
                {
                    s.Active = false;
                    rk.Active = false;
                    ctx.AddScore(rk.Tier == 3 ? 100 : (rk.Tier == 2 ? 150 : 220), rk.Pos);
                    ctx.Audio.PlaySfx(SfxId.Explosion, 0.9f + (3 - rk.Tier) * 0.2f, 0.55f);
                    ctx.Particles.SpawnExplosion(rk.Pos, Palette.ElectricCobalt, Palette.MarqueeAmber, 18, 220f, rk.Radius * 1.4f);
                    if (rk.Tier > 1)
                    {
                        SpawnRock(rk.Pos, rk.Tier - 1, 125f + ctx.Wave * 16f);
                        SpawnRock(rk.Pos, rk.Tier - 1, 125f + ctx.Wave * 16f);
                    }
                    break;
                }
            }
        }

        // Update rocks
        int alive = 0;
        for (int i = 0; i < _rocks.Length; i++)
        {
            ref Rock rk = ref _rocks[i];
            if (!rk.Active) continue;
            alive++;
            rk.Angle += rk.Spin * dt;
            rk.Pos = Physics2D.WrapPosition(rk.Pos + rk.Vel * dt, 0, GameContext.Width, 56, GameContext.Height - 26);

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_p1Pos, 15f, rk.Pos, rk.Radius * 0.85f))
            {
                ctx.RegisterPlayerDamage(_p1Pos);
                _invuln = 1.8f;
                _p1Vel = Vector2.Zero;
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1000, _p1Pos);
            if (ctx.Wave > 4) ctx.TriggerVictory();
            else SpawnBelt(ctx.Wave);
        }
    }

    private void UpdateShip(GameContext ctx, PlayerInputState inp, ref Vector2 pos, ref Vector2 vel, ref float ang, ref float fireCd, float dt, Color trailCol)
    {
        if (fireCd > 0f) fireCd -= dt;
        ang += inp.Move.X * 4.4f * dt;
        Vector2 forward = new(MathF.Cos(ang), MathF.Sin(ang));

        if (inp.Move.Y < -0.15f)
        {
            vel += forward * (460f * dt);
            ctx.Particles.SpawnNeonTrail(pos - forward * 16f, Palette.SunsetCoral, 5.5f, 0.16f);
        }
        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.95f))
        {
            vel = forward * 540f;
            ctx.Particles.SpawnShockwave(pos, trailCol, 55f, 0.25f, 3f);
        }

        vel *= MathF.Pow(0.985f, dt * 60f);
        if (vel.Length() > 520f) vel = Vector2.Normalize(vel) * 520f;
        pos = Physics2D.WrapPosition(pos + vel * dt, 0, GameContext.Width, 56, GameContext.Height - 26);

        if ((inp.FireHeld || inp.FirePressed) && fireCd <= 0f)
        {
            fireCd = 0.16f;
            Fire(pos, ang);
            ctx.Audio.PlaySfx(SfxId.Laser, 1.05f, 0.45f);
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, Palette.RoyalViolet);

        for (int i = 0; i < _rocks.Length; i++)
        {
            ref readonly Rock rk = ref _rocks[i];
            if (!rk.Active) continue;
            Color edge = rk.Tier == 3 ? Palette.ElectricCobalt : (rk.Tier == 2 ? Palette.RoyalViolet : Palette.PhosphorMint);
            Raylib.DrawPoly(rk.Pos, 7, rk.Radius, rk.Angle * (180f / MathF.PI), Palette.WithAlpha(edge, 38));
            Raylib.DrawPolyLinesEx(rk.Pos, 7, rk.Radius, rk.Angle * (180f / MathF.PI), 2.5f, edge);
        }

        for (int i = 0; i < _shots.Length; i++)
        {
            if (!_shots[i].Active) continue;
            Raylib.DrawCircleV(_shots[i].Pos, 4f, Palette.MarqueeAmber);
        }

        if (_invuln <= 0f || ((int)(ctx.ElapsedSeconds * 16f) & 1) == 0)
            DrawDriftShip(_p1Pos, _p1Ang, Palette.ElectricCobalt);
        if (ctx.TwoPlayerMode)
            DrawDriftShip(_p2Pos, _p2Ang, Palette.PhosphorMint);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    private static void DrawDriftShip(Vector2 pos, float ang, Color col)
    {
        Vector2 f = new(MathF.Cos(ang), MathF.Sin(ang));
        Vector2 r = new(-f.Y, f.X);
        Vector2 nose = pos + f * 20f;
        Vector2 left = pos - f * 14f - r * 14f;
        Vector2 right = pos - f * 14f + r * 14f;
        Raylib.DrawTriangle(nose, left, right, col);
        Raylib.DrawTriangleLines(nose, left, right, Palette.WarmIvory);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Clear Asteroid Sector {ctx.Wave}/4", $"Bersihkan Sektor Asteroid {ctx.Wave}/4");
}
