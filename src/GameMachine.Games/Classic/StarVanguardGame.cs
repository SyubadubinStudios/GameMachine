using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Star Vanguard (Galactic Formation Reborn) — Galaga inspired vertical space shooter
/// with diving alien wings, dual-fighter upgrade, barrel dash, Flagship Boss, and Hyper Beam Ultimate.
/// </summary>
public sealed class StarVanguardGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private struct Bullet { public Vector2 Pos, Vel; public bool Enemy, Active; }
    private struct Invader
    {
        public Vector2 Home, Pos, Vel;
        public int Hp, Type;
        public bool Diving, Active;
        public float FireTimer;
    }

    private readonly Bullet[] _bullets = new Bullet[128];
    private readonly Invader[] _enemies = new Invader[40];
    private Vector2 _shipPos;
    private float _fireCd;
    private float _beamTimer;
    private float _invuln;
    private bool _dualFighter;
    private float _formationPhase;
    private float _diveTimer;
    private readonly Random _rng = new(202);

    public StarVanguardGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        _shipPos = new Vector2(GameContext.Width * 0.5f, GameContext.Height - 78f);
        _dualFighter = false;
        _beamTimer = 0f;
        _invuln = 1f;
        SpawnWave(ctx.Wave);
    }

    private void SpawnWave(int wave)
    {
        Array.Clear(_bullets);
        Array.Clear(_enemies);
        int idx = 0;
        int rows = 4;
        int cols = 8;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (idx >= _enemies.Length) break;
                float hx = 240f + c * 112f;
                float hy = 115f + r * 62f;
                _enemies[idx++] = new Invader
                {
                    Home = new Vector2(hx, hy),
                    Pos = new Vector2(hx, -40f - r * 50f),
                    Hp = r == 0 ? 3 + wave : 1,
                    Type = r == 0 ? 2 : (r == 1 ? 1 : 0),
                    Active = true,
                    FireTimer = 1.0f + (float)_rng.NextDouble() * 3.0f
                };
            }
        }
        _diveTimer = 2.0f;
    }

    private void FireBullet(Vector2 pos, Vector2 vel, bool enemy)
    {
        for (int i = 0; i < _bullets.Length; i++)
        {
            if (_bullets[i].Active) continue;
            _bullets[i] = new Bullet { Pos = pos, Vel = vel, Enemy = enemy, Active = true };
            return;
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _formationPhase += dt * (1.8f + ctx.Wave * 0.25f);
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;
        if (_beamTimer > 0f) _beamTimer -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.18f, 0.85f))
            ctx.Particles.SpawnShockwave(_shipPos, Palette.ElectricCobalt, 48f, 0.22f, 3f);

        float spd = ctx.DashTimer > 0f ? 680f : 390f;
        _shipPos.X = Math.Clamp(_shipPos.X + inp.Move.X * spd * dt, 58f, GameContext.Width - 58f);
        _shipPos.Y = Math.Clamp(_shipPos.Y + inp.Move.Y * spd * 0.65f * dt, GameContext.Height - 210f, GameContext.Height - 58f);
        if (ctx.DashTimer > 0f) ctx.Particles.SpawnNeonTrail(_shipPos, Palette.ElectricCobalt, 8f);

        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = _dualFighter ? 0.12f : 0.15f;
            if (_dualFighter)
            {
                FireBullet(_shipPos + new Vector2(-14, -18), new Vector2(0, -680f), false);
                FireBullet(_shipPos + new Vector2(14, -18), new Vector2(0, -680f), false);
            }
            else
            {
                FireBullet(_shipPos + new Vector2(0, -20), new Vector2(0, -680f), false);
            }
            ctx.Audio.PlaySfx(SfxId.Laser, 1.15f, 0.48f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _beamTimer = 1.6f;
            _dualFighter = true;
            ctx.Particles.SpawnShockwave(_shipPos, Palette.MarqueeAmber, 160f, 0.45f, 6f);
        }

        // Launch diving squads
        _diveTimer -= dt;
        if (_diveTimer <= 0f)
        {
            _diveTimer = MathF.Max(0.75f, 2.2f - ctx.Wave * 0.25f);
            for (int tries = 0; tries < 8; tries++)
            {
                int pick = _rng.Next(_enemies.Length);
                if (_enemies[pick].Active && !_enemies[pick].Diving)
                {
                    _enemies[pick].Diving = true;
                    _enemies[pick].Vel = Physics2D.SafeNormalize(_shipPos - _enemies[pick].Pos) * (250f + ctx.Wave * 28f);
                    break;
                }
            }
        }

        // Update enemies
        int alive = 0;
        for (int i = 0; i < _enemies.Length; i++)
        {
            ref Invader e = ref _enemies[i];
            if (!e.Active) continue;
            alive++;

            if (_beamTimer > 0f && MathF.Abs(e.Pos.X - _shipPos.X) < 58f && e.Pos.Y < _shipPos.Y)
            {
                e.Hp = 0;
                DestroyEnemy(ctx, ref e);
                continue;
            }

            if (e.Diving)
            {
                e.Pos += e.Vel * dt;
                e.Vel.X += MathF.Sin(ctx.ElapsedSeconds * 5f + i) * 140f * dt;
                if (e.Pos.Y > GameContext.Height + 35f)
                {
                    e.Pos = new Vector2(e.Home.X, -30f);
                    e.Diving = false;
                }
            }
            else
            {
                Vector2 desired = e.Home + new Vector2(MathF.Sin(_formationPhase) * 68f, MathF.Cos(_formationPhase * 1.4f + i * 0.2f) * 10f);
                e.Pos = Vector2.Lerp(e.Pos, desired, MathF.Min(1f, dt * 4.5f));
            }

            e.FireTimer -= dt;
            if (e.FireTimer <= 0f && e.Pos.Y > 60f)
            {
                e.FireTimer = 2.4f + (float)_rng.NextDouble() * 3.2f;
                Vector2 dir = Physics2D.SafeNormalize(_shipPos - e.Pos);
                FireBullet(e.Pos + new Vector2(0, 14), dir * (250f + ctx.Wave * 22f), true);
            }

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_shipPos, 17f, e.Pos, 18f))
            {
                ctx.RegisterPlayerDamage(_shipPos);
                _invuln = 1.6f;
                _dualFighter = false;
                e.Active = false;
            }
        }

        // Update bullets
        for (int i = 0; i < _bullets.Length; i++)
        {
            ref Bullet b = ref _bullets[i];
            if (!b.Active) continue;
            b.Pos += b.Vel * dt;
            if (b.Pos.Y < 45f || b.Pos.Y > GameContext.Height || b.Pos.X < 0 || b.Pos.X > GameContext.Width)
            {
                b.Active = false;
                continue;
            }

            if (b.Enemy)
            {
                if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(b.Pos, 6f, _shipPos, 16f))
                {
                    b.Active = false;
                    ctx.RegisterPlayerDamage(_shipPos);
                    _invuln = 1.5f;
                    _dualFighter = false;
                }
            }
            else
            {
                for (int eIdx = 0; eIdx < _enemies.Length; eIdx++)
                {
                    ref Invader e = ref _enemies[eIdx];
                    if (!e.Active) continue;
                    if (Physics2D.CircleCircle(b.Pos, 7f, e.Pos, 20f))
                    {
                        b.Active = false;
                        e.Hp--;
                        ctx.Particles.SpawnHitSparks(b.Pos, Palette.MarqueeAmber, 8, 190f);
                        if (e.Hp <= 0) DestroyEnemy(ctx, ref e);
                        else ctx.Audio.PlaySfx(SfxId.HitLight, 1.2f, 0.5f);
                        break;
                    }
                }
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1200, _shipPos);
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 4) ctx.TriggerVictory();
            else SpawnWave(ctx.Wave);
        }
    }

    private void DestroyEnemy(GameContext ctx, ref Invader e)
    {
        e.Active = false;
        int pts = e.Type == 2 ? 320 : (e.Type == 1 ? 180 : 100);
        if (e.Diving) pts += 80;
        ctx.AddScore(pts, e.Pos);
        ctx.Audio.PlaySfx(SfxId.Explosion, e.Type == 2 ? 0.85f : 1.1f, 0.65f);
        ctx.Particles.SpawnExplosion(e.Pos, e.Type == 2 ? Palette.MarqueeAmber : Palette.CandyRed, Palette.ElectricCobalt, 22, 240f, 55f);
        if (e.Type == 2 && !_dualFighter)
        {
            _dualFighter = true;
            ctx.Particles.SpawnPopup(_shipPos - new Vector2(40, 30), "DUAL WING!", Palette.PhosphorMint, 1.15f);
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        // Parallax scrolling starfield
        for (int s = 0; s < 90; s++)
        {
            float sx = ((s * 173) % GameContext.Width);
            float sy = (((s * 97) + ctx.ElapsedSeconds * (45f + (s % 4) * 35f)) % (GameContext.Height - 54)) + 54f;
            Raylib.DrawCircleV(new Vector2(sx, sy), (s % 3 == 0) ? 2.2f : 1.2f, Palette.WithAlpha(Palette.WarmIvory, (byte)(90 + (s % 4) * 35)));
        }

        // Ultimate Hyper Beam
        if (_beamTimer > 0f)
        {
            float w = 52f + 12f * MathF.Sin(ctx.ElapsedSeconds * 35f);
            Raylib.DrawRectangle((int)(_shipPos.X - w), 54, (int)(w * 2), (int)(_shipPos.Y - 54), Palette.WithAlpha(Palette.MarqueeAmber, 120));
            Raylib.DrawRectangle((int)(_shipPos.X - w * 0.45f), 54, (int)(w * 0.9f), (int)(_shipPos.Y - 54), Palette.WarmIvory);
        }

        // Invaders
        for (int i = 0; i < _enemies.Length; i++)
        {
            ref readonly Invader e = ref _enemies[i];
            if (!e.Active) continue;
            Color col = e.Type == 2 ? Palette.MarqueeAmber : (e.Type == 1 ? Palette.CandyRed : Palette.RoyalViolet);
            Vector2 p = e.Pos;
            Raylib.DrawTriangle(p + new Vector2(0, 16), p + new Vector2(18, -10), p + new Vector2(-18, -10), col);
            Raylib.DrawTriangle(p + new Vector2(0, -16), p + new Vector2(-12, 2), p + new Vector2(12, 2), Palette.WarmIvory);
            if (e.Type == 2) Raylib.DrawCircleLines((int)p.X, (int)p.Y, 22f, Palette.WithAlpha(Palette.MarqueeAmber, 120));
        }

        // Bullets
        for (int i = 0; i < _bullets.Length; i++)
        {
            ref readonly Bullet b = ref _bullets[i];
            if (!b.Active) continue;
            Color c = b.Enemy ? Palette.CandyRed : Palette.PhosphorMint;
            Raylib.DrawCircleV(b.Pos, b.Enemy ? 5f : 4f, c);
            Raylib.DrawCircleV(b.Pos, 2f, Palette.WarmIvory);
        }

        // Player Vanguard Ship
        if (_invuln <= 0f || ((int)(ctx.ElapsedSeconds * 18f) & 1) == 0)
        {
            DrawShip(_shipPos, Palette.ElectricCobalt);
            if (_dualFighter)
            {
                DrawShip(_shipPos + new Vector2(-24, 8), Palette.PhosphorMint, 0.72f);
                DrawShip(_shipPos + new Vector2(24, 8), Palette.PhosphorMint, 0.72f);
            }
        }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    private static void DrawShip(Vector2 p, Color wing, float sc = 1f)
    {
        Raylib.DrawTriangle(p + new Vector2(0, -22 * sc), p + new Vector2(-20 * sc, 16 * sc), p + new Vector2(20 * sc, 16 * sc), wing);
        Raylib.DrawTriangle(p + new Vector2(0, -14 * sc), p + new Vector2(-8 * sc, 12 * sc), p + new Vector2(8 * sc, 12 * sc), Palette.WarmIvory);
        Raylib.DrawCircleV(p + new Vector2(0, 18 * sc), 5f * sc, Palette.MarqueeAmber);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Defeat Wave {ctx.Wave}/4", $"Kalahkan Gelombang {ctx.Wave}/4");
}
