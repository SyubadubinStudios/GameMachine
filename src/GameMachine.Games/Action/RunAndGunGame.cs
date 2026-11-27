using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Action;

public sealed record RunAndGunTheme(
    string BossTitle,
    Color SkyTop,
    Color SkyBottom,
    Color GroundColor,
    Color HeroColor,
    Color EnemyColor,
    Color BossColor,
    bool SpreadDefault);

/// <summary>
/// Explosive side-scrolling Run &amp; Gun platformer powering Chrome Commando &amp; Vanguard Force.
/// Supports 8-way firing, grenades, Spread/Heavy Laser crates, Dash roll, Orbital Mech Strike Ultimate,
/// Giant Boss encounters, and 2P Local Co-op.
/// </summary>
public sealed class RunAndGunGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly RunAndGunTheme _theme;

    private struct Shot { public Vector2 Pos, Vel; public bool Enemy, Heavy, Active; }
    private struct Trooper { public Vector2 Pos; public int Hp; public float FireTimer; public bool Active; }

    private static readonly Rectangle[] Platforms =
    {
        new(180, 480, 250, 16),
        new(520, 390, 260, 16),
        new(860, 470, 240, 16)
    };

    private const float FloorY = 612f;
    private readonly Shot[] _shots = new Shot[140];
    private readonly Trooper[] _enemies = new Trooper[16];
    private Vector2 _p1Pos, _p1Vel, _p1Aim = Vector2.UnitX;
    private float _fireCd, _grenadeCd, _invuln, _spawnTimer, _scroll;
    private bool _grounded, _spreadMode;
    private int _kills;
    private int _bossHp, _bossMaxHp;
    private Vector2 _bossPos;
    private float _bossFireTimer;
    private readonly Random _rng = new(1101);

    public RunAndGunGame(GameDescriptor descriptor, RunAndGunTheme theme)
    {
        Descriptor = descriptor;
        _theme = theme;
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        Array.Clear(_shots);
        Array.Clear(_enemies);
        _p1Pos = new Vector2(180f, FloorY - 22f);
        _p1Vel = Vector2.Zero;
        _p1Aim = Vector2.UnitX;
        _grounded = true;
        _spreadMode = _theme.SpreadDefault;
        _kills = 0;
        _bossHp = 0;
        _invuln = 1.2f;
        _spawnTimer = 0.6f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _scroll += dt * 115f;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_grenadeCd > 0f) _grenadeCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        if (inp.Move.LengthSquared() > 0.05f)
            _p1Aim = Physics2D.SafeNormalize(inp.Move);

        if (inp.DashPressed && ctx.TryTriggerDash(0.22f, 0.85f))
        {
            _p1Vel.X = (_p1Aim.X >= 0 ? 1f : -1f) * 520f;
            ctx.Particles.SpawnShockwave(_p1Pos, Palette.PhosphorMint, 48f, 0.22f, 3f);
        }

        float runSpd = ctx.DashTimer > 0f ? 470f : 290f;
        _p1Vel.X = inp.Move.X * runSpd;
        if (inp.JumpPressed && _grounded)
        {
            _p1Vel.Y = -590f;
            _grounded = false;
            ctx.Audio.PlaySfx(SfxId.Jump);
        }

        _p1Vel.Y += 1450f * dt;
        _p1Pos += _p1Vel * dt;
        _p1Pos.X = Math.Clamp(_p1Pos.X, 42f, GameContext.Width - 64f);

        _grounded = false;
        if (_p1Pos.Y >= FloorY - 22f)
        {
            _p1Pos.Y = FloorY - 22f;
            _p1Vel.Y = 0f;
            _grounded = true;
        }
        else if (_p1Vel.Y >= 0f)
        {
            for (int i = 0; i < Platforms.Length; i++)
            {
                var pl = Platforms[i];
                if (_p1Pos.X >= pl.X && _p1Pos.X <= pl.X + pl.Width &&
                    _p1Pos.Y + 22f >= pl.Y && _p1Pos.Y + 22f <= pl.Y + 18f)
                {
                    _p1Pos.Y = pl.Y - 22f;
                    _p1Vel.Y = 0f;
                    _grounded = true;
                    break;
                }
            }
        }

        // Fire primary weapon
        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = _spreadMode ? 0.16f : 0.11f;
            Vector2 dir = _p1Aim.LengthSquared() > 0.1f ? _p1Aim : Vector2.UnitX;
            if (_spreadMode)
            {
                for (int a = -1; a <= 1; a++)
                {
                    float ang = MathF.Atan2(dir.Y, dir.X) + a * 0.17f;
                    SpawnShot(_p1Pos + new Vector2(0, -6), new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 740f, false, false);
                }
            }
            else
            {
                SpawnShot(_p1Pos + new Vector2(0, -6), dir * 820f, false, false);
            }
            ctx.Audio.PlaySfx(SfxId.Laser, 1.1f, 0.45f);
        }

        // Grenade / Heavy Alt
        if (inp.AltPressed && _grenadeCd <= 0f)
        {
            _grenadeCd = 0.75f;
            SpawnShot(_p1Pos + new Vector2(0, -14), new Vector2((_p1Aim.X >= 0 ? 1f : -1f) * 440f, -340f), false, true);
            ctx.Audio.PlaySfx(SfxId.HeavyShot, 1.0f, 0.65f);
        }

        // Ultimate: Orbital Barrage
        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _spreadMode = true;
            for (int k = 0; k < 6; k++)
            {
                Vector2 bp = new(240f + k * 175f, 360f + (k % 2) * 160f);
                ctx.Particles.SpawnExplosion(bp, Palette.MarqueeAmber, Palette.CandyRed, 28, 280f, 110f);
            }
            for (int i = 0; i < _enemies.Length; i++)
            {
                if (_enemies[i].Active) { _enemies[i].Active = false; _kills++; ctx.AddScore(220, _enemies[i].Pos); }
            }
            if (_bossHp > 0) _bossHp = Math.Max(1, _bossHp - 120);
        }

        // Spawn soldiers until Boss triggers at 14 kills
        if (_bossHp <= 0 && !ctx.IsBossActive)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = 0.85f;
                SpawnTrooper();
            }
            if (_kills >= 14)
            {
                ctx.IsBossActive = true;
                ctx.Wave = 2;
                _bossMaxHp = 320;
                _bossHp = _bossMaxHp;
                _bossPos = new Vector2(1070f, 430f);
                _bossFireTimer = 1.2f;
                ctx.Audio.PlaySfx(SfxId.BossWarning);
            }
        }

        // Update enemies
        for (int i = 0; i < _enemies.Length; i++)
        {
            ref Trooper e = ref _enemies[i];
            if (!e.Active) continue;
            e.Pos.X -= 115f * dt;
            if (e.Pos.X < -40f) { e.Active = false; continue; }
            e.FireTimer -= dt;
            if (e.FireTimer <= 0f)
            {
                e.FireTimer = 1.6f + (float)_rng.NextDouble() * 1.1f;
                Vector2 dir = Physics2D.SafeNormalize(_p1Pos - e.Pos);
                SpawnShot(e.Pos + new Vector2(-12, -8), dir * 320f, true, false);
            }
            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_p1Pos, 18f, e.Pos, 18f))
            {
                ctx.RegisterPlayerDamage(_p1Pos);
                _invuln = 1.5f;
            }
        }

        // Update Boss
        if (_bossHp > 0)
        {
            _bossPos.Y = 390f + MathF.Sin(ctx.ElapsedSeconds * 1.9f) * 95f;
            _bossFireTimer -= dt;
            if (_bossFireTimer <= 0f)
            {
                _bossFireTimer = 1.05f;
                for (int a = -1; a <= 1; a++)
                {
                    Vector2 baseDir = Physics2D.SafeNormalize(_p1Pos - _bossPos);
                    float ang = MathF.Atan2(baseDir.Y, baseDir.X) + a * 0.24f;
                    SpawnShot(_bossPos + new Vector2(-58, 0), new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 340f, true, false);
                }
                ctx.Audio.PlaySfx(SfxId.HeavyShot, 0.7f, 0.55f);
            }
        }

        // Update projectiles
        for (int i = 0; i < _shots.Length; i++)
        {
            ref Shot s = ref _shots[i];
            if (!s.Active) continue;
            if (s.Heavy) s.Vel.Y += 980f * dt;
            s.Pos += s.Vel * dt;
            if (s.Pos.X < 0 || s.Pos.X > GameContext.Width || s.Pos.Y < 50 || s.Pos.Y > FloorY)
            {
                if (s.Heavy)
                    ctx.Particles.SpawnExplosion(s.Pos, Palette.MarqueeAmber, Palette.SunsetCoral, 18, 220f, 65f);
                s.Active = false;
                continue;
            }

            if (s.Enemy)
            {
                if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(s.Pos, 6f, _p1Pos, 16f))
                {
                    s.Active = false;
                    ctx.RegisterPlayerDamage(_p1Pos);
                    _invuln = 1.5f;
                }
            }
            else
            {
                for (int e = 0; e < _enemies.Length; e++)
                {
                    if (!_enemies[e].Active) continue;
                    if (Physics2D.CircleCircle(s.Pos, s.Heavy ? 28f : 8f, _enemies[e].Pos, 20f))
                    {
                        s.Active = false;
                        _enemies[e].Hp -= s.Heavy ? 3 : 1;
                        ctx.Particles.SpawnHitSparks(s.Pos, Palette.MarqueeAmber, 8, 200f);
                        if (_enemies[e].Hp <= 0)
                        {
                            _enemies[e].Active = false;
                            _kills++;
                            if (_kills == 6) { _spreadMode = true; ctx.Particles.SpawnPopup(_p1Pos - new Vector2(40, 45), "SPREAD GUN!", Palette.PhosphorMint, 1.2f); }
                            ctx.AddScore(200, _enemies[e].Pos);
                            ctx.Audio.PlaySfx(SfxId.Explosion, 1.15f, 0.55f);
                            ctx.Particles.SpawnExplosion(_enemies[e].Pos, Palette.SunsetCoral, Palette.MarqueeAmber, 18, 220f, 52f);
                        }
                        break;
                    }
                }

                if (s.Active && _bossHp > 0 && Physics2D.CircleCircle(s.Pos, s.Heavy ? 32f : 10f, _bossPos, 74f))
                {
                    s.Active = false;
                    _bossHp -= s.Heavy ? 18 : 6;
                    ctx.AddScore(60, s.Pos);
                    ctx.Particles.SpawnHitSparks(s.Pos, Palette.MarqueeAmber, 10, 220f);
                    if (_bossHp <= 0)
                    {
                        ctx.AddScore(3000, _bossPos);
                        ctx.Audio.PlaySfx(SfxId.Explosion, 0.65f, 0.9f);
                        ctx.Particles.SpawnExplosion(_bossPos, Palette.MarqueeAmber, Palette.CandyRed, 64, 380f, 200f);
                        ctx.TriggerVictory();
                    }
                }
            }
        }
    }

    private void SpawnShot(Vector2 pos, Vector2 vel, bool enemy, bool heavy)
    {
        for (int i = 0; i < _shots.Length; i++)
        {
            if (_shots[i].Active) continue;
            _shots[i] = new Shot { Pos = pos, Vel = vel, Enemy = enemy, Heavy = heavy, Active = true };
            return;
        }
    }

    private void SpawnTrooper()
    {
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i].Active) continue;
            float ey = _rng.NextDouble() < 0.35 ? 450f : FloorY - 22f;
            _enemies[i] = new Trooper { Pos = new Vector2(GameContext.Width + 24f, ey), Hp = 2, FireTimer = 1.0f, Active = true };
            return;
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, (int)FloorY - 54, _theme.SkyTop, _theme.SkyBottom);

        // Scrolling bridge steel trusses
        for (int x = -120; x < GameContext.Width + 120; x += 120)
        {
            float sx = x - (_scroll % 120f);
            Raylib.DrawLineEx(new Vector2(sx, FloorY), new Vector2(sx + 60, FloorY - 120), 4f, Palette.WithAlpha(Palette.AnodizedSteel, 160));
            Raylib.DrawLineEx(new Vector2(sx + 60, FloorY - 120), new Vector2(sx + 120, FloorY), 4f, Palette.WithAlpha(Palette.AnodizedSteel, 160));
        }

        // Ground & platforms
        Raylib.DrawRectangle(0, (int)FloorY, GameContext.Width, GameContext.Height - (int)FloorY, _theme.GroundColor);
        Raylib.DrawLineEx(new Vector2(0, FloorY), new Vector2(GameContext.Width, FloorY), 3f, Palette.PhosphorMint);
        for (int i = 0; i < Platforms.Length; i++)
        {
            Raylib.DrawRectangleRounded(Platforms[i], 0.25f, 4, Palette.AnodizedSteel);
            Raylib.DrawRectangleRoundedLinesEx(Platforms[i], 0.25f, 4, 1.5f, Palette.MarqueeAmber);
        }

        // Enemies (HD Cyber Troopers!)
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (!_enemies[i].Active) continue;
            Vector2 p = _enemies[i].Pos;
            SpriteRenderer2D.DrawCharacter(
                ctx.Assets,
                "spr_trooper_enemy",
                p + new Vector2(0, 22f),
                heightPx: 88f,
                facing: -1f,
                accentColor: _theme.EnemyColor,
                time: ctx.ElapsedSeconds + i * 0.4f,
                isMoving: true,
                tintStrength: 0.18f);
        }

        // Boss Hover Dreadnought / Plasma Warship!
        if (_bossHp > 0)
        {
            SpriteRenderer2D.DrawCenteredSprite(
                ctx.Assets,
                "spr_dreadnought_boss",
                _bossPos,
                sizePx: 215f,
                facing: -1f,
                accentColor: _theme.BossColor,
                time: ctx.ElapsedSeconds,
                hoverBob: true,
                tintStrength: 0.16f,
                spriteFacesLeft: true,
                drawShadow: false);

            // Pulsing energy reactor glow on front core
            float corePulse = 14f + 4f * MathF.Sin(ctx.ElapsedSeconds * 12f);
            Raylib.DrawCircleV(_bossPos + new Vector2(-42f, -4f), corePulse, Palette.WithAlpha(Palette.CandyRed, 95));
            DrawHelpers.DrawProgressBar(new Rectangle(390, 66, 500, 16), _bossHp / (float)_bossMaxHp, Palette.CandyRed, Palette.AnodizedSteel, Palette.MarqueeAmber);
            DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, _theme.BossTitle, 640, 84, 20, 1.5f, Palette.MarqueeAmber);
        }

        // Shots
        for (int i = 0; i < _shots.Length; i++)
        {
            if (!_shots[i].Active) continue;
            Color c = _shots[i].Enemy ? Palette.CandyRed : (_shots[i].Heavy ? Palette.MarqueeAmber : Palette.PhosphorMint);
            Raylib.DrawCircleV(_shots[i].Pos, _shots[i].Heavy ? 9f : 5.5f, Palette.WithAlpha(c, 120));
            Raylib.DrawCircleV(_shots[i].Pos, _shots[i].Heavy ? 5.5f : 3.2f, Palette.WarmIvory);
        }

        // Commando Hero (HD Tactical Commando Sprite + Aim Laser + Invuln Shield Halo!)
        {
            float aimFace = _p1Aim.X >= -0.05f ? 1f : -1f;
            bool moving = MathF.Abs(_p1Vel.X) > 20f;
            SpriteRenderer2D.DrawCharacter(
                ctx.Assets,
                "spr_commando_hero",
                _p1Pos + new Vector2(0, 22f),
                heightPx: 94f,
                facing: aimFace,
                accentColor: _theme.HeroColor,
                time: ctx.ElapsedSeconds,
                zElevation: _grounded ? 0f : 12f,
                isMoving: moving,
                attackTimer: _fireCd > 0.06f ? 0.12f : 0f,
                tintStrength: 0.14f,
                showGroundRing: true);

            if (_invuln > 0f)
            {
                float pulse = 0.55f + 0.45f * MathF.Sin(ctx.ElapsedSeconds * 18f);
                Raylib.DrawCircleLines((int)_p1Pos.X, (int)(_p1Pos.Y - 24f), 46f, Palette.WithAlpha(Palette.PhosphorMint, (byte)(180 * pulse)));
            }

            // Subtle aiming laser reticle line
            Vector2 muzzle = _p1Pos + new Vector2(aimFace * 30f, -20f);
            Raylib.DrawLineEx(muzzle, muzzle + _p1Aim * 38f, 2f, Palette.WithAlpha(Palette.MarqueeAmber, 165));
            if (_fireCd > 0.07f)
                Raylib.DrawCircleV(muzzle + _p1Aim * 10f, 8f, Palette.WithAlpha(Palette.MarqueeAmber, 185));
        }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        _bossHp > 0
            ? Localization.Pick($"DESTROY {_theme.BossTitle}!", $"HANCURKAN {_theme.BossTitle}!")
            : Localization.Pick($"Hostiles Eliminated: {_kills}/14", $"Musuh Dikalahkan: {_kills}/14");
}
