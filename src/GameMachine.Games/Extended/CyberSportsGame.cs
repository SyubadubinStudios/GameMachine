using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record CyberSportsTheme(Color CourtCol, Color LineCol, Color P1Col, Color P2Col, Color DiscCol, float DiscSpeed = 560f);

/// <summary>
/// High-Velocity Arcade Sports Arena (Windjammers / Neo-Pong / Super Arcade Disc Reborn archetype).
/// Curve shots, dash-dives, Super Shot Ultimate, AI Rival &amp; 2P Local Versus!
/// </summary>
public sealed class CyberSportsGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly CyberSportsTheme _theme;

    private Vector2 _p1, _p2, _disc, _discVel;
    private int _s1, _s2;
    private float _curve;

    public CyberSportsGame(GameDescriptor desc, CyberSportsTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 5, twoPlayer: ctx.TwoPlayerMode);
        _s1 = _s2 = 0;
        ResetServe(1f);
    }

    private void ResetServe(float dir)
    {
        _p1 = new Vector2(120, 380);
        _p2 = new Vector2(GameContext.Width - 120, 380);
        _disc = new Vector2(640, 380);
        _discVel = new Vector2(dir * _theme.DiscSpeed, 145f);
        _curve = 0f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var i1 = ctx.Input.P1;
        if (i1.DashPressed && ctx.TryTriggerDash(0.18f, 0.8f))
            ctx.Particles.SpawnShockwave(_p1, _theme.P1Col, 50f, 0.22f, 3f);

        float spd = ctx.DashTimer > 0f ? 680f : 430f;
        _p1.X = Math.Clamp(_p1.X + i1.Move.X * spd * 0.65f * dt, 76f, 440f);
        _p1.Y = Math.Clamp(_p1.Y + i1.Move.Y * spd * dt, 108f, GameContext.Height - 76f);

        if (ctx.TwoPlayerMode)
        {
            _p2.X = Math.Clamp(_p2.X + ctx.Input.P2.Move.X * 280f * dt, GameContext.Width - 440f, GameContext.Width - 76f);
            _p2.Y = Math.Clamp(_p2.Y + ctx.Input.P2.Move.Y * 430f * dt, 108f, GameContext.Height - 76f);
        }
        else
        {
            _p2.Y = Physics2D.MoveToward(_p2.Y, Math.Clamp(_disc.Y, 108f, GameContext.Height - 76f), dt * 365f);
        }

        if (i1.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _discVel = new Vector2(MathF.Abs(_discVel.X) * 1.45f, (_p2.Y > 380 ? -240f : 240f));
            _curve = 580f;
            ctx.Particles.SpawnExplosion(_disc, Palette.MarqueeAmber, _theme.DiscCol, 28, 260f, 95f);
        }

        _discVel.Y += _curve * dt;
        _curve *= MathF.Pow(0.95f, dt * 60f);
        _disc += _discVel * dt;
        ctx.Particles.SpawnNeonTrail(_disc, _theme.DiscCol, 7f, 0.16f);

        if (_disc.Y < 86f) { _disc.Y = 86f; _discVel.Y = MathF.Abs(_discVel.Y); ctx.Audio.PlaySfx(SfxId.UiHover, 1.3f, 0.4f); }
        if (_disc.Y > GameContext.Height - 54f) { _disc.Y = GameContext.Height - 54f; _discVel.Y = -MathF.Abs(_discVel.Y); ctx.Audio.PlaySfx(SfxId.UiHover, 1.3f, 0.4f); }

        if (_discVel.X < 0 && Physics2D.CircleCircle(_disc, 14f, _p1, 34f))
        {
            float boost = i1.FireHeld ? 1.18f : 1.04f;
            _discVel.X = MathF.Min(920f, MathF.Abs(_discVel.X) * boost);
            _discVel.Y = (_disc.Y - _p1.Y) * 8.5f + i1.Move.Y * 140f;
            _curve = i1.AltHeld ? i1.Move.Y * 450f : 0f;
            ctx.AddScore(100, _disc);
            ctx.Audio.PlaySfx(SfxId.HitHeavy, 1.2f, 0.55f);
            ctx.Particles.SpawnHitSparks(_disc, _theme.P1Col, 14, 240f);
        }
        else if (_discVel.X > 0 && Physics2D.CircleCircle(_disc, 14f, _p2, 34f))
        {
            _discVel.X = -MathF.Min(900f, MathF.Abs(_discVel.X) * 1.03f);
            _discVel.Y = (_disc.Y - _p2.Y) * 7.5f;
            ctx.Audio.PlaySfx(SfxId.HitLight, 1.0f, 0.5f);
            ctx.Particles.SpawnHitSparks(_disc, _theme.P2Col, 12, 220f);
        }

        if (_disc.X > GameContext.Width - 40f)
        {
            _s1++;
            ctx.AddScore(750, new Vector2(GameContext.Width - 120, 360));
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            ctx.Particles.SpawnExplosion(_disc, Palette.MarqueeAmber, _theme.P1Col, 32, 280f, 110f);
            if (_s1 >= 5) ctx.TriggerVictory();
            else ResetServe(-1f);
        }
        else if (_disc.X < 40f)
        {
            _s2++;
            ctx.RegisterPlayerDamage(new Vector2(120, 360));
            if (_s2 >= 5) ctx.TriggerGameOver();
            else ResetServe(1f);
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        Raylib.DrawRectangle(48, 72, GameContext.Width - 96, GameContext.Height - 112, _theme.CourtCol);
        Raylib.DrawRectangleLinesEx(new Rectangle(48, 72, GameContext.Width - 96, GameContext.Height - 112), 3f, _theme.LineCol);
        Raylib.DrawLineEx(new Vector2(640, 72), new Vector2(640, GameContext.Height - 40), 2f, Palette.WithAlpha(_theme.LineCol, 140));
        Raylib.DrawCircleLines(640, 376, 86f, Palette.WithAlpha(_theme.LineCol, 140));

        DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, $"{_s1}  —  {_s2}", 640, 88, 48, 2f, Palette.MarqueeAmber);

        SpriteRenderer2D.DrawCharacter(
            ctx.Assets,
            "spr_cyber_athlete",
            _p1 + new Vector2(0, 32f),
            heightPx: 88f,
            facing: 1f,
            accentColor: _theme.P1Col,
            time: ctx.ElapsedSeconds,
            isMoving: ctx.Input.P1.Move.LengthSquared() > 0.05f,
            tintStrength: 0.22f,
            showGroundRing: true);

        SpriteRenderer2D.DrawCharacter(
            ctx.Assets,
            "spr_cyber_athlete",
            _p2 + new Vector2(0, 32f),
            heightPx: 88f,
            facing: -1f,
            accentColor: _theme.P2Col,
            time: ctx.ElapsedSeconds + 0.7f,
            isMoving: true,
            tintStrength: 0.36f,
            showGroundRing: true);

        // Spinning glowing cyber disc
        Raylib.DrawCircleV(_disc, 17f, Palette.WithAlpha(_theme.DiscCol, 85));
        Raylib.DrawCircleV(_disc, 13f, _theme.DiscCol);
        Raylib.DrawCircleLines((int)_disc.X, (int)_disc.Y, 13f, Palette.WarmIvory);
        Raylib.DrawRing(_disc, 5f, 8f, ctx.ElapsedSeconds * 420f, ctx.ElapsedSeconds * 420f + 220f, 12, Palette.MarqueeAmber);
        Raylib.DrawCircleV(_disc, 4f, Palette.WarmIvory);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"First to 5 Goals · {_s1}-{_s2}", $"Pertama 5 Gol · {_s1}-{_s2}");
}
