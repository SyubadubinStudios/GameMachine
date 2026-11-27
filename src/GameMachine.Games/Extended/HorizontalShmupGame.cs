using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record ShmupTheme(string BossName, Color NebulaCol, Color ShipCol, Color EnemyCol, Color BossCol, float SpeedScale = 1f);

/// <summary>
/// Horizontal Side-Scrolling Space Shmup (Gradius / R-Type / Darius Reborn archetype).
/// Features orbiting Option Pods, rapid laser bursts, Dash warp, Biomech Boss, and Mega Beam Ultimate (1P/2P).
/// </summary>
public sealed class HorizontalShmupGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly ShmupTheme _theme;

    private struct Bolt { public Vector2 Pos, Vel; public bool Enemy, Active; }
    private struct Drone { public Vector2 Pos; public float Phase, FireCd; public int Hp; public bool IsBoss, Active; }

    private readonly Bolt[] _bolts = new Bolt[128];
    private readonly Drone[] _drones = new Drone[20];
    private Vector2 _ship;
    private float _fireCd, _spawnCd, _beamTimer, _invuln;
    private int _kills;
    private readonly Random _rng = new(1707);

    public HorizontalShmupGame(GameDescriptor desc, ShmupTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        Array.Clear(_bolts);
        Array.Clear(_drones);
        _ship = new Vector2(180, 360);
        _kills = 0;
        _beamTimer = 0f;
        _invuln = 1.2f;
        _spawnCd = 0.5f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;
        if (_beamTimer > 0f) _beamTimer -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.85f))
            ctx.Particles.SpawnShockwave(_ship, _theme.ShipCol, 55f, 0.25f, 3f);

        float spd = (ctx.DashTimer > 0f ? 620f : 365f) * _theme.SpeedScale;
        _ship.X = Math.Clamp(_ship.X + inp.Move.X * spd * dt, 60f, 840f);
        _ship.Y = Math.Clamp(_ship.Y + inp.Move.Y * spd * dt, 92f, GameContext.Height - 72f);

        Vector2 podTop = _ship + new Vector2(-28, -36);
        Vector2 podBot = _ship + new Vector2(-28, 36);

        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = 0.12f;
            SpawnBolt(_ship + new Vector2(22, 0), new Vector2(820, 0), false);
            SpawnBolt(podTop + new Vector2(12, 0), new Vector2(780, -35), false);
            SpawnBolt(podBot + new Vector2(12, 0), new Vector2(780, 35), false);
            ctx.Audio.PlaySfx(SfxId.Laser, 1.25f, 0.4f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _beamTimer = 1.6f;
            ctx.Particles.SpawnShockwave(_ship, Palette.MarqueeAmber, 140f, 0.4f, 6f);
        }

        _spawnCd -= dt;
        if (_spawnCd <= 0f && _kills < 18)
        {
            _spawnCd = 0.65f / _theme.SpeedScale;
            SpawnDrone(false);
        }
        else if (_kills >= 18 && !ctx.IsBossActive)
        {
            ctx.IsBossActive = true;
            ctx.Wave = 2;
            SpawnDrone(true);
            ctx.Audio.PlaySfx(SfxId.BossWarning);
        }

        for (int i = 0; i < _drones.Length; i++)
        {
            ref Drone d = ref _drones[i];
            if (!d.Active) continue;
            d.Phase += dt * 3.2f;
            if (d.IsBoss)
            {
                d.Pos.X = Physics2D.MoveToward(d.Pos.X, 1040f, dt * 150f);
                d.Pos.Y = 360f + MathF.Sin(d.Phase * 0.6f) * 165f;
            }
            else
            {
                d.Pos.X -= 220f * _theme.SpeedScale * dt;
                d.Pos.Y += MathF.Sin(d.Phase) * 120f * dt;
                if (d.Pos.X < -40f) { d.Active = false; continue; }
            }

            if (_beamTimer > 0f && MathF.Abs(d.Pos.Y - _ship.Y) < 62f && d.Pos.X > _ship.X)
            {
                d.Hp -= 2;
                if (d.Hp <= 0) KillDrone(ctx, ref d);
                continue;
            }

            d.FireCd -= dt;
            if (d.FireCd <= 0f)
            {
                d.FireCd = d.IsBoss ? 0.75f : 1.7f;
                SpawnBolt(d.Pos + new Vector2(-24, 0), Physics2D.SafeNormalize(_ship - d.Pos) * 340f, true);
            }

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_ship, 18f, d.Pos, d.IsBoss ? 56f : 20f))
            {
                ctx.RegisterPlayerDamage(_ship);
                _invuln = 1.5f;
            }
        }

        for (int i = 0; i < _bolts.Length; i++)
        {
            ref Bolt b = ref _bolts[i];
            if (!b.Active) continue;
            b.Pos += b.Vel * dt;
            if (b.Pos.X < 0 || b.Pos.X > GameContext.Width || b.Pos.Y < 54 || b.Pos.Y > GameContext.Height - 24) { b.Active = false; continue; }

            if (b.Enemy)
            {
                if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(b.Pos, 6f, _ship, 16f))
                { b.Active = false; ctx.RegisterPlayerDamage(_ship); _invuln = 1.5f; }
            }
            else
            {
                for (int d = 0; d < _drones.Length; d++)
                {
                    if (!_drones[d].Active) continue;
                    if (Physics2D.CircleCircle(b.Pos, 7f, _drones[d].Pos, _drones[d].IsBoss ? 58f : 20f))
                    {
                        b.Active = false;
                        _drones[d].Hp--;
                        ctx.Particles.SpawnHitSparks(b.Pos, Palette.MarqueeAmber, 6, 170f);
                        if (_drones[d].Hp <= 0) KillDrone(ctx, ref _drones[d]);
                        break;
                    }
                }
            }
        }
    }

    private void KillDrone(GameContext ctx, ref Drone d)
    {
        d.Active = false;
        _kills++;
        ctx.AddScore(d.IsBoss ? 3200 : 180, d.Pos);
        ctx.Audio.PlaySfx(SfxId.Explosion, d.IsBoss ? 0.65f : 1.15f, 0.55f);
        ctx.Particles.SpawnExplosion(d.Pos, d.IsBoss ? _theme.BossCol : _theme.EnemyCol, Palette.MarqueeAmber, d.IsBoss ? 52 : 18, 250f, d.IsBoss ? 150f : 50f);
        if (d.IsBoss) ctx.TriggerVictory();
    }

    private void SpawnBolt(Vector2 p, Vector2 v, bool enemy)
    {
        for (int i = 0; i < _bolts.Length; i++)
            if (!_bolts[i].Active) { _bolts[i] = new Bolt { Pos = p, Vel = v, Enemy = enemy, Active = true }; return; }
    }

    private void SpawnDrone(bool boss)
    {
        for (int i = 0; i < _drones.Length; i++)
            if (!_drones[i].Active)
            {
                _drones[i] = new Drone
                {
                    Pos = new Vector2(GameContext.Width + 45f, boss ? 360f : _rng.Next(110, 620)),
                    Hp = boss ? 55 : 2,
                    FireCd = 1.0f,
                    IsBoss = boss,
                    Active = true
                };
                return;
            }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        Raylib.DrawRectangleGradientH(0, 54, GameContext.Width, GameContext.Height - 80, Palette.CabinetVoid, Palette.WithAlpha(_theme.NebulaCol, 70));
        for (int s = 0; s < 75; s++)
        {
            float sx = GameContext.Width - (((s * 179 + ctx.ElapsedSeconds * (90f + (s % 4) * 55f))) % GameContext.Width);
            float sy = 64f + (s * 97) % (GameContext.Height - 96);
            Raylib.DrawCircleV(new Vector2(sx, sy), (s % 3 == 0) ? 2.2f : 1.2f, Palette.WithAlpha(Palette.WarmIvory, 165));
        }

        if (_beamTimer > 0f)
        {
            Raylib.DrawRectangle((int)_ship.X + 18, (int)_ship.Y - 46, GameContext.Width - (int)_ship.X, 92, Palette.WithAlpha(Palette.MarqueeAmber, 125));
            Raylib.DrawRectangle((int)_ship.X + 18, (int)_ship.Y - 18, GameContext.Width - (int)_ship.X, 36, Palette.WarmIvory);
        }

        for (int i = 0; i < _drones.Length; i++)
        {
            if (!_drones[i].Active) continue;
            var d = _drones[i];
            if (d.IsBoss)
            {
                SpriteRenderer2D.DrawCenteredSprite(
                    ctx.Assets,
                    "spr_dreadnought_boss",
                    d.Pos,
                    sizePx: 196f,
                    facing: -1f,
                    accentColor: _theme.BossCol,
                    time: ctx.ElapsedSeconds,
                    hoverBob: true,
                    tintStrength: 0.20f,
                    spriteFacesLeft: true,
                    drawShadow: false);
            }
            else
            {
                SpriteRenderer2D.DrawAlienInvader(d.Pos, 1, _theme.EnemyCol, ctx.ElapsedSeconds + i * 0.4f, 0.95f);
            }
        }

        for (int i = 0; i < _bolts.Length; i++)
            if (_bolts[i].Active)
            {
                Color c = _bolts[i].Enemy ? Palette.CandyRed : Palette.PhosphorMint;
                Raylib.DrawCircleV(_bolts[i].Pos, _bolts[i].Enemy ? 6.5f : 5f, Palette.WithAlpha(c, 120));
                Raylib.DrawCircleV(_bolts[i].Pos, 3f, Palette.WarmIvory);
            }

        // Detailed Horizontal Starfighter + 2 Orbiting Option Pods
        SpriteRenderer2D.DrawStarfighter(_ship, 0f, _theme.ShipCol, Palette.MarqueeAmber, 1.05f, ctx.ElapsedSeconds);
        Vector2 podTop = _ship + new Vector2(-28, -36);
        Vector2 podBot = _ship + new Vector2(-28, 36);
        Raylib.DrawCircleV(podTop, 10f, Palette.WithAlpha(Palette.MarqueeAmber, 75));
        Raylib.DrawPoly(podTop, 6, 8f, ctx.ElapsedSeconds * 160f, Palette.MarqueeAmber);
        Raylib.DrawCircleV(podTop, 3.5f, Palette.WarmIvory);
        Raylib.DrawCircleV(podBot, 10f, Palette.WithAlpha(Palette.MarqueeAmber, 75));
        Raylib.DrawPoly(podBot, 6, 8f, -ctx.ElapsedSeconds * 160f, Palette.MarqueeAmber);
        Raylib.DrawCircleV(podBot, 3.5f, Palette.WarmIvory);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        ctx.IsBossActive
            ? Localization.Pick($"BOSS: {_theme.BossName}", $"BOS: {_theme.BossName}")
            : Localization.Pick($"Squadrons Cleared: {_kills}/18", $"Skuadron Hancur: {_kills}/18");
}
