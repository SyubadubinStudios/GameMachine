using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record BubbleTheme(Color BubbleCol, Color HeroCol, Color CritterCol, Color AccentCol, float SpeedScale = 1f);

/// <summary>
/// Luminous Bubble Trapper &amp; Chain Popper (Bubble Bobble / Puzzle Bobble Reborn archetype).
/// Trap patrolling arcade critters inside floating energy bubbles then dash-pop chains for combo multipliers!
/// </summary>
public sealed class BubblePopperGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly BubbleTheme _theme;

    private struct Bubble { public Vector2 Pos, Vel; public float Life; public bool HasFoe, Active; }
    private struct Critter { public Vector2 Pos; public float DirX; public bool Active; }

    private static readonly Rectangle[] Platforms =
    {
        new(110, 500, 340, 14), new(830, 500, 340, 14),
        new(360, 360, 560, 14),
        new(140, 225, 300, 14), new(840, 225, 300, 14)
    };

    private const float FloorY = 635f;
    private readonly Bubble[] _bubbles = new Bubble[32];
    private readonly Critter[] _critters = new Critter[12];
    private Vector2 _pos, _vel;
    private float _facing = 1f, _fireCd, _invuln;
    private bool _grounded;

    public BubblePopperGame(GameDescriptor desc, BubbleTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        SpawnRoom(ctx.Wave);
    }

    private void SpawnRoom(int wave)
    {
        Array.Clear(_bubbles);
        Array.Clear(_critters);
        _pos = new Vector2(220, FloorY - 20f);
        _vel = Vector2.Zero;
        _invuln = 1.2f;
        int n = Math.Min(_critters.Length, 5 + wave * 2);
        for (int i = 0; i < n; i++)
        {
            _critters[i] = new Critter
            {
                Pos = new Vector2(220f + (i * 145) % 860, i % 3 == 0 ? 205f : (i % 3 == 1 ? 340f : 480f)),
                DirX = (i & 1) == 0 ? 1f : -1f,
                Active = true
            };
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        if (MathF.Abs(inp.Move.X) > 0.1f) _facing = MathF.Sign(inp.Move.X);
        if (inp.DashPressed && ctx.TryTriggerDash(0.20f, 0.85f))
            _vel.X = _facing * 540f;

        _vel.X = Physics2D.MoveToward(_vel.X, inp.Move.X * 290f * _theme.SpeedScale, 1800f * dt);
        if (inp.JumpPressed && _grounded) { _vel.Y = -590f; _grounded = false; ctx.Audio.PlaySfx(SfxId.Jump); }
        _vel.Y += 1350f * dt;
        _pos += _vel * dt;
        _pos.X = Math.Clamp(_pos.X, 42f, GameContext.Width - 42f);

        _grounded = false;
        if (_pos.Y >= FloorY - 20f) { _pos.Y = FloorY - 20f; _vel.Y = 0f; _grounded = true; }
        else if (_vel.Y >= 0f)
        {
            foreach (var pl in Platforms)
                if (_pos.X >= pl.X && _pos.X <= pl.X + pl.Width && _pos.Y + 20f >= pl.Y && _pos.Y + 20f <= pl.Y + 18f)
                { _pos.Y = pl.Y - 20f; _vel.Y = 0f; _grounded = true; break; }
        }

        if ((inp.FirePressed || inp.FireHeld) && _fireCd <= 0f)
        {
            _fireCd = 0.22f;
            for (int i = 0; i < _bubbles.Length; i++)
            {
                if (_bubbles[i].Active) continue;
                _bubbles[i] = new Bubble { Pos = _pos + new Vector2(_facing * 24f, -4f), Vel = new Vector2(_facing * 420f, -24f), Life = 6.5f, Active = true };
                ctx.Audio.PlaySfx(SfxId.Pickup, 1.35f, 0.45f);
                break;
            }
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Bubble Storm traps and pops all critters on screen!
            for (int i = 0; i < _critters.Length; i++)
                if (_critters[i].Active)
                {
                    _critters[i].Active = false;
                    ctx.AddScore(300, _critters[i].Pos);
                    ctx.Particles.SpawnExplosion(_critters[i].Pos, _theme.BubbleCol, Palette.MarqueeAmber, 18, 220f, 65f);
                }
        }

        // Update bubbles
        int trappedCount = 0;
        for (int i = 0; i < _bubbles.Length; i++)
        {
            ref Bubble b = ref _bubbles[i];
            if (!b.Active) continue;
            b.Life -= dt;
            if (b.Life <= 0f) { b.Active = false; continue; }
            b.Vel.X *= MathF.Pow(0.95f, dt * 60f);
            b.Vel.Y = Physics2D.MoveToward(b.Vel.Y, -45f, dt * 160f);
            b.Pos += b.Vel * dt;
            b.Pos.Y = MathF.Max(88f, b.Pos.Y);

            if (!b.HasFoe)
            {
                for (int c = 0; c < _critters.Length; c++)
                {
                    if (!_critters[c].Active) continue;
                    if (Physics2D.CircleCircle(b.Pos, 20f, _critters[c].Pos, 18f))
                    {
                        _critters[c].Active = false;
                        b.HasFoe = true;
                        b.Life = 8.0f;
                        ctx.Audio.PlaySfx(SfxId.PowerUp, 1.25f, 0.5f);
                        break;
                    }
                }
            }
            if (b.HasFoe)
            {
                trappedCount++;
                if (Physics2D.CircleCircle(_pos, 22f, b.Pos, 24f))
                {
                    b.Active = false;
                    ctx.AddScore(450, b.Pos);
                    ctx.Audio.PlaySfx(SfxId.Explosion, 1.4f, 0.55f);
                    ctx.Particles.SpawnExplosion(b.Pos, _theme.BubbleCol, Palette.MarqueeAmber, 22, 230f, 65f);
                }
            }
        }

        int freeCritters = 0;
        for (int i = 0; i < _critters.Length; i++)
        {
            ref Critter c = ref _critters[i];
            if (!c.Active) continue;
            freeCritters++;
            c.Pos.X += c.DirX * (115f + ctx.Wave * 16f) * _theme.SpeedScale * dt;
            if (c.Pos.X < 65f || c.Pos.X > GameContext.Width - 65f) c.DirX = -c.DirX;

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_pos, 16f, c.Pos, 16f))
            {
                ctx.RegisterPlayerDamage(_pos);
                _invuln = 1.6f;
            }
        }

        if (freeCritters == 0 && trappedCount == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1200, _pos);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else SpawnRoom(ctx.Wave);
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.BubbleCol);
        Raylib.DrawRectangle(0, (int)FloorY, GameContext.Width, GameContext.Height - (int)FloorY, Palette.AnodizedSteel);
        foreach (var pl in Platforms)
        {
            Raylib.DrawRectangleRounded(pl, 0.35f, 4, Palette.PanelElevated);
            Raylib.DrawRectangleRoundedLinesEx(pl, 0.35f, 4, 1.5f, _theme.AccentCol);
        }

        for (int i = 0; i < _critters.Length; i++)
            if (_critters[i].Active)
            {
                SpriteRenderer2D.DrawCharacter(
                    ctx.Assets,
                    "spr_dungeon_monster",
                    _critters[i].Pos + new Vector2(0, 18f),
                    heightPx: 50f,
                    facing: _critters[i].DirX,
                    accentColor: _theme.CritterCol,
                    time: ctx.ElapsedSeconds + i * 0.4f,
                    isMoving: true,
                    tintStrength: 0.18f);
            }

        for (int i = 0; i < _bubbles.Length; i++)
            if (_bubbles[i].Active)
            {
                Vector2 bp = _bubbles[i].Pos;
                if (_bubbles[i].HasFoe)
                {
                    SpriteRenderer2D.DrawCenteredSprite(
                        ctx.Assets,
                        "spr_dungeon_monster",
                        bp,
                        sizePx: 30f,
                        facing: 1f,
                        accentColor: _theme.CritterCol,
                        time: ctx.ElapsedSeconds,
                        rotationDeg: MathF.Sin(ctx.ElapsedSeconds * 8f + i) * 14f,
                        tintStrength: 0.2f,
                        drawShadow: false);
                }
                Raylib.DrawCircleV(bp, 23f, Palette.WithAlpha(_theme.BubbleCol, _bubbles[i].HasFoe ? (byte)115 : (byte)75));
                Raylib.DrawCircleLines((int)bp.X, (int)bp.Y, 23f, Palette.WarmIvory);
                Raylib.DrawCircleV(bp + new Vector2(-7, -7), 4.5f, Palette.WithAlpha(Palette.WarmIvory, 170));
            }

        SpriteRenderer2D.DrawCharacter(
            ctx.Assets,
            "spr_dungeon_hero",
            _pos + new Vector2(0, 20f),
            heightPx: 58f,
            facing: _facing,
            accentColor: _theme.HeroCol,
            time: ctx.ElapsedSeconds,
            zElevation: _grounded ? 0f : 10f,
            isMoving: MathF.Abs(_vel.X) > 20f,
            tintStrength: 0.18f,
            showGroundRing: true);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Trap & Pop Critters · Room {ctx.Wave}/3", $"Tangkap & Pecahkan Gelembung · Ruang {ctx.Wave}/3");
}
