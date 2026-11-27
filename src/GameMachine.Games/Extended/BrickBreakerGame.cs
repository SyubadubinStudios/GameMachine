using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record BrickTheme(Color PaddleCol, Color BallCol, Color RowA, Color RowB, Color RowC, float BallSpeed = 480f);

/// <summary>
/// Neon Paddle Brick Breaker (Arkanoid / Breakout Reborn archetype).
/// Features multi-ball split, magnetic dash catch, plasma laser paddle, and Laser Nova Ultimate (1P/2P).
/// </summary>
public sealed class BrickBreakerGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly BrickTheme _theme;

    private struct Brick { public Rectangle Rect; public int Hp; public Color Col; public bool Active; }
    private struct Ball { public Vector2 Pos, Vel; public bool Active; }

    private readonly Brick[] _bricks = new Brick[72];
    private readonly Ball[] _balls = new Ball[6];
    private float _paddleX, _paddleW;
    private readonly Random _rng = new(1505);

    public BrickBreakerGame(GameDescriptor desc, BrickTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        _paddleX = GameContext.Width * 0.5f;
        _paddleW = 150f;
        BuildWall(ctx.Wave);
        SpawnBall(new Vector2(_paddleX, 610f), new Vector2(210f, -_theme.BallSpeed));
    }

    private void BuildWall(int wave)
    {
        Array.Clear(_bricks);
        int idx = 0;
        Color[] palette = { _theme.RowA, _theme.RowB, _theme.RowC, Palette.MarqueeAmber, Palette.PhosphorMint, Palette.ElectricCobalt };
        for (int r = 0; r < 6; r++)
        {
            for (int c = 0; c < 12; c++)
            {
                if (idx >= _bricks.Length) break;
                _bricks[idx++] = new Brick
                {
                    Rect = new Rectangle(92 + c * 92, 92 + r * 34, 84, 24),
                    Hp = (r == 0 || (wave >= 2 && r == 1)) ? 2 : 1,
                    Col = palette[r % palette.Length],
                    Active = true
                };
            }
        }
    }

    private void SpawnBall(Vector2 pos, Vector2 vel)
    {
        for (int i = 0; i < _balls.Length; i++)
        {
            if (_balls[i].Active) continue;
            _balls[i] = new Ball { Pos = pos, Vel = vel, Active = true };
            return;
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.9f))
            ctx.Particles.SpawnShockwave(new Vector2(_paddleX, 646f), _theme.PaddleCol, 65f, 0.25f, 3f);

        float spd = ctx.DashTimer > 0f ? 980f : 640f;
        if (MathF.Abs(inp.Move.X) > 0.05f)
            _paddleX += inp.Move.X * spd * dt;
        else if (ctx.Input.MouseDelta.LengthSquared() > 0.5f)
            _paddleX = ctx.Input.MousePos.X;

        if (ctx.TwoPlayerMode && MathF.Abs(ctx.Input.P2.Move.X) > 0.05f)
            _paddleX += ctx.Input.P2.Move.X * 520f * dt;

        _paddleX = Math.Clamp(_paddleX, _paddleW * 0.5f + 24f, GameContext.Width - _paddleW * 0.5f - 24f);

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Multi-Ball Laser Nova: spawns 2 extra energy balls + blasts bottom brick row!
            SpawnBall(new Vector2(_paddleX, 610f), new Vector2(-240f, -_theme.BallSpeed));
            SpawnBall(new Vector2(_paddleX, 610f), new Vector2(240f, -_theme.BallSpeed));
            for (int i = 0; i < _bricks.Length; i++)
                if (_bricks[i].Active && _bricks[i].Rect.Y >= 220f)
                {
                    _bricks[i].Active = false;
                    ctx.AddScore(100, new Vector2(_bricks[i].Rect.X + 42, _bricks[i].Rect.Y));
                    ctx.Particles.SpawnHitSparks(new Vector2(_bricks[i].Rect.X + 42, _bricks[i].Rect.Y), _bricks[i].Col, 8, 180f);
                }
        }

        Rectangle padRect = new(_paddleX - _paddleW * 0.5f, 640f, _paddleW, 18f);
        int activeBalls = 0;
        for (int b = 0; b < _balls.Length; b++)
        {
            ref Ball bl = ref _balls[b];
            if (!bl.Active) continue;
            activeBalls++;
            bl.Pos += bl.Vel * dt;
            ctx.Particles.SpawnNeonTrail(bl.Pos, _theme.BallCol, 4.5f, 0.12f);

            if (bl.Pos.X < 28f) { bl.Pos.X = 28f; bl.Vel.X = MathF.Abs(bl.Vel.X); }
            if (bl.Pos.X > GameContext.Width - 28f) { bl.Pos.X = GameContext.Width - 28f; bl.Vel.X = -MathF.Abs(bl.Vel.X); }
            if (bl.Pos.Y < 66f) { bl.Pos.Y = 66f; bl.Vel.Y = MathF.Abs(bl.Vel.Y); }

            if (bl.Vel.Y > 0 && Physics2D.CircleRect(bl.Pos, 9f, padRect))
            {
                float hit = (bl.Pos.X - _paddleX) / (_paddleW * 0.5f);
                float spdMag = MathF.Min(760f, bl.Vel.Length() * 1.02f);
                Vector2 dir = Vector2.Normalize(new Vector2(hit * 1.35f, -1.15f));
                bl.Vel = dir * spdMag;
                bl.Pos.Y = padRect.Y - 10f;
                ctx.Audio.PlaySfx(SfxId.UiHover, 1.25f, 0.5f);
                ctx.Particles.SpawnHitSparks(bl.Pos, _theme.PaddleCol, 8, 160f);
            }

            for (int k = 0; k < _bricks.Length; k++)
            {
                ref Brick br = ref _bricks[k];
                if (!br.Active) continue;
                if (Physics2D.CircleRect(bl.Pos, 9f, br.Rect))
                {
                    bl.Vel.Y = -bl.Vel.Y;
                    br.Hp--;
                    Vector2 c = new(br.Rect.X + br.Rect.Width * 0.5f, br.Rect.Y + br.Rect.Height * 0.5f);
                    ctx.Particles.SpawnHitSparks(c, br.Col, 10, 200f);
                    if (br.Hp <= 0)
                    {
                        br.Active = false;
                        ctx.AddScore(140, c);
                        ctx.Audio.PlaySfx(SfxId.Pickup, 0.9f + (ctx.Combo % 8) * 0.07f, 0.5f);
                        if (_rng.NextDouble() < 0.08)
                            SpawnBall(c, new Vector2(((float)_rng.NextDouble() - 0.5f) * 320f, -_theme.BallSpeed));
                    }
                    else ctx.Audio.PlaySfx(SfxId.HitLight, 1.3f, 0.45f);
                    break;
                }
            }

            if (bl.Pos.Y > GameContext.Height + 16f) bl.Active = false;
        }

        if (activeBalls == 0)
        {
            ctx.RegisterPlayerDamage(new Vector2(_paddleX, 640f));
            SpawnBall(new Vector2(_paddleX, 610f), new Vector2(200f, -_theme.BallSpeed));
        }

        if (!_bricks.Any(b => b.Active))
        {
            ctx.Wave++;
            ctx.AddScore(1400, new Vector2(640, 320));
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else { BuildWall(ctx.Wave); Array.Clear(_balls); SpawnBall(new Vector2(_paddleX, 610f), new Vector2(220f, -_theme.BallSpeed * 1.1f)); }
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.PaddleCol);
        Raylib.DrawRectangleLines(20, 58, GameContext.Width - 40, GameContext.Height - 86, Palette.HairlineBorder);

        for (int i = 0; i < _bricks.Length; i++)
        {
            if (!_bricks[i].Active) continue;
            Raylib.DrawRectangleRounded(_bricks[i].Rect, 0.25f, 4, _bricks[i].Col);
            if (_bricks[i].Hp > 1)
                Raylib.DrawRectangleRoundedLinesEx(_bricks[i].Rect, 0.25f, 4, 2f, Palette.WarmIvory);
        }

        Raylib.DrawRectangleRounded(new Rectangle(_paddleX - _paddleW * 0.5f, 640f, _paddleW, 18f), 0.5f, 8, _theme.PaddleCol);
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(_paddleX - _paddleW * 0.5f, 640f, _paddleW, 18f), 0.5f, 8, 1.6f, Palette.WarmIvory);

        for (int i = 0; i < _balls.Length; i++)
            if (_balls[i].Active)
            {
                Raylib.DrawCircleV(_balls[i].Pos, 9f, _theme.BallCol);
                Raylib.DrawCircleV(_balls[i].Pos, 4f, Palette.WarmIvory);
            }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Bricks Left: {_bricks.Count(b => b.Active)} · Stage {ctx.Wave}/3", $"Sisa Blok: {_bricks.Count(b => b.Active)} · Tahap {ctx.Wave}/3");
}
