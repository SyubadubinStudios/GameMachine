using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record TwinStickTheme(string BossName, Color ArenaCol, Color HeroCol, Color SwarmCol, Color BossCol, float SpeedScale = 1f);

/// <summary>
/// 360-Degree Twin-Stick Arena Survival Shooter (Robotron / Smash TV / Shock Troopers Reborn archetype).
/// Aim freely with Mouse or Movement direction, dash through bullet swarms, defeat wave bosses (1P/2P).
/// </summary>
public sealed class TwinStickArenaGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly TwinStickTheme _theme;

    private struct Enemy { public Vector2 Pos; public int Hp; public bool IsBoss, Active; }
    private struct Bullet { public Vector2 Pos, Vel; public bool Active; }

    private readonly Enemy[] _enemies = new Enemy[28];
    private readonly Bullet[] _bullets = new Bullet[96];
    private Vector2 _p1, _p2, _aimDir = Vector2.UnitX;
    private float _fireCd, _spawnCd, _invuln;
    private int _kills;
    private readonly Random _rng = new(1606);

    public TwinStickArenaGame(GameDescriptor desc, TwinStickTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        Array.Clear(_enemies);
        Array.Clear(_bullets);
        _p1 = new Vector2(580, 380);
        _p2 = new Vector2(700, 380);
        _kills = 0;
        _invuln = 1.2f;
        _spawnCd = 0.5f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.85f))
            ctx.Particles.SpawnShockwave(_p1, _theme.HeroCol, 58f, 0.25f, 3f);

        float spd = (ctx.DashTimer > 0f ? 520f : 295f) * _theme.SpeedScale;
        _p1.X = Math.Clamp(_p1.X + inp.Move.X * spd * dt, 54f, GameContext.Width - 54f);
        _p1.Y = Math.Clamp(_p1.Y + inp.Move.Y * spd * dt, 78f, GameContext.Height - 54f);

        if (ctx.TwoPlayerMode)
        {
            _p2.X = Math.Clamp(_p2.X + ctx.Input.P2.Move.X * 295f * dt, 54f, GameContext.Width - 54f);
            _p2.Y = Math.Clamp(_p2.Y + ctx.Input.P2.Move.Y * 295f * dt, 78f, GameContext.Height - 54f);
        }

        if (ctx.Input.MousePos.LengthSquared() > 10f)
            _aimDir = Physics2D.SafeNormalize(ctx.Input.MousePos - _p1);
        else if (inp.Move.LengthSquared() > 0.1f)
            _aimDir = Physics2D.SafeNormalize(inp.Move);

        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = 0.095f;
            SpawnBullet(_p1 + _aimDir * 18f, _aimDir * 780f);
            if (ctx.TwoPlayerMode) SpawnBullet(_p2 + _aimDir * 18f, _aimDir * 780f);
            ctx.Audio.PlaySfx(SfxId.Laser, 1.2f, 0.35f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // 360° Overdrive Ring
            for (int k = 0; k < 24; k++)
            {
                float a = k * (MathF.PI * 2f / 24f);
                SpawnBullet(_p1, new Vector2(MathF.Cos(a), MathF.Sin(a)) * 720f);
            }
            ctx.Particles.SpawnShockwave(_p1, Palette.MarqueeAmber, 280f, 0.45f, 6f);
        }

        // Spawn waves & Boss at 25 kills
        _spawnCd -= dt;
        if (_spawnCd <= 0f && _kills < 25)
        {
            _spawnCd = MathF.Max(0.28f, (0.78f - ctx.Wave * 0.1f) / _theme.SpeedScale);
            SpawnEnemy(false);
        }
        else if (_kills >= 25 && !ctx.IsBossActive)
        {
            ctx.IsBossActive = true;
            ctx.Wave = 3;
            SpawnEnemy(true);
            ctx.Audio.PlaySfx(SfxId.BossWarning);
        }

        // Update bullets
        for (int i = 0; i < _bullets.Length; i++)
        {
            ref Bullet b = ref _bullets[i];
            if (!b.Active) continue;
            b.Pos += b.Vel * dt;
            if (b.Pos.X < 20 || b.Pos.X > GameContext.Width - 20 || b.Pos.Y < 56 || b.Pos.Y > GameContext.Height - 28)
            { b.Active = false; continue; }

            for (int e = 0; e < _enemies.Length; e++)
            {
                ref Enemy en = ref _enemies[e];
                if (!en.Active) continue;
                float r = en.IsBoss ? 44f : 18f;
                if (Physics2D.CircleCircle(b.Pos, 6f, en.Pos, r))
                {
                    b.Active = false;
                    en.Hp--;
                    ctx.Particles.SpawnHitSparks(b.Pos, Palette.MarqueeAmber, 6, 190f);
                    if (en.Hp <= 0)
                    {
                        en.Active = false;
                        _kills++;
                        ctx.AddScore(en.IsBoss ? 3000 : 150, en.Pos);
                        ctx.Audio.PlaySfx(SfxId.Explosion, en.IsBoss ? 0.7f : 1.15f, 0.55f);
                        ctx.Particles.SpawnExplosion(en.Pos, en.IsBoss ? _theme.BossCol : _theme.SwarmCol, Palette.MarqueeAmber, en.IsBoss ? 48 : 16, 250f, en.IsBoss ? 140f : 48f);
                        if (en.IsBoss) ctx.TriggerVictory();
                    }
                    break;
                }
            }
        }

        // Update enemies
        for (int i = 0; i < _enemies.Length; i++)
        {
            ref Enemy en = ref _enemies[i];
            if (!en.Active) continue;
            Vector2 dir = Physics2D.SafeNormalize(_p1 - en.Pos);
            float eSpd = (en.IsBoss ? 115f : 132f + ctx.Wave * 16f) * _theme.SpeedScale;
            en.Pos += dir * eSpd * dt;
            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_p1, 15f, en.Pos, en.IsBoss ? 42f : 16f))
            {
                ctx.RegisterPlayerDamage(_p1);
                _invuln = 1.5f;
                if (!en.IsBoss) en.Active = false;
            }
        }
    }

    private void SpawnBullet(Vector2 p, Vector2 v)
    {
        for (int i = 0; i < _bullets.Length; i++)
            if (!_bullets[i].Active) { _bullets[i] = new Bullet { Pos = p, Vel = v, Active = true }; return; }
    }

    private void SpawnEnemy(bool boss)
    {
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i].Active) continue;
            int edge = _rng.Next(4);
            Vector2 pos = edge switch
            {
                0 => new Vector2(40, _rng.Next(80, 660)),
                1 => new Vector2(GameContext.Width - 40, _rng.Next(80, 660)),
                2 => new Vector2(_rng.Next(60, 1220), 72),
                _ => new Vector2(_rng.Next(60, 1220), 675)
            };
            _enemies[i] = new Enemy { Pos = pos, Hp = boss ? 45 : 2, IsBoss = boss, Active = true };
            return;
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.ArenaCol);
        Raylib.DrawRectangleLines(32, 66, GameContext.Width - 64, GameContext.Height - 102, _theme.ArenaCol);

        for (int i = 0; i < _enemies.Length; i++)
        {
            if (!_enemies[i].Active) continue;
            bool isBoss = _enemies[i].IsBoss;
            float face = _p1.X >= _enemies[i].Pos.X ? 1f : -1f;
            SpriteRenderer2D.DrawCenteredSprite(
                ctx.Assets,
                isBoss ? "spr_brawler_boss" : "spr_trooper_enemy",
                _enemies[i].Pos,
                sizePx: isBoss ? 112f : 48f,
                facing: face,
                accentColor: isBoss ? _theme.BossCol : _theme.SwarmCol,
                time: ctx.ElapsedSeconds + i * 0.3f,
                hoverBob: true,
                tintStrength: isBoss ? 0.20f : 0.26f,
                showAuraRing: isBoss);
        }

        for (int i = 0; i < _bullets.Length; i++)
            if (_bullets[i].Active)
            {
                Raylib.DrawCircleV(_bullets[i].Pos, 6f, Palette.WithAlpha(Palette.MarqueeAmber, 125));
                Raylib.DrawCircleV(_bullets[i].Pos, 3.2f, Palette.WarmIvory);
            }

        // Aim laser + Hero Commando Sprite
        Raylib.DrawLineEx(_p1, _p1 + _aimDir * 44f, 2.2f, Palette.WithAlpha(Palette.MarqueeAmber, 165));
        SpriteRenderer2D.DrawCenteredSprite(
            ctx.Assets,
            "spr_commando_hero",
            _p1,
            sizePx: 56f,
            facing: _aimDir.X >= 0f ? 1f : -1f,
            accentColor: _theme.HeroCol,
            time: ctx.ElapsedSeconds,
            hoverBob: ctx.Input.P1.Move.LengthSquared() > 0.05f,
            tintStrength: 0.20f,
            showAuraRing: true);
        if (ctx.TwoPlayerMode)
        {
            SpriteRenderer2D.DrawCenteredSprite(
                ctx.Assets,
                "spr_commando_hero",
                _p2,
                sizePx: 56f,
                facing: _aimDir.X >= 0f ? 1f : -1f,
                accentColor: Palette.PhosphorMint,
                time: ctx.ElapsedSeconds + 0.5f,
                hoverBob: true,
                tintStrength: 0.32f,
                showAuraRing: true);
        }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        ctx.IsBossActive
            ? Localization.Pick($"BOSS: {_theme.BossName}", $"BOS: {_theme.BossName}")
            : Localization.Pick($"Swarm Cleared: {_kills}/25", $"Musuh Hancur: {_kills}/25");
}
