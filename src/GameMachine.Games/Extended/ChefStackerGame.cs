using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record ChefTheme(Color FloorCol, Color HeroCol, Color FoeCol, Color AccentCol, float SpeedScale = 1f);

/// <summary>
/// Culinary Platform Stacker (BurgerTime Reborn archetype).
/// Walk across ingredients on multi-tier kitchen girders to drop stacked burgers onto chasing food-bots!
/// </summary>
public sealed class ChefStackerGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly ChefTheme _theme;

    private static readonly float[] FloorY = { 170f, 300f, 430f, 560f, 648f };
    private static readonly float[] LadX = { 220f, 440f, 640f, 840f, 1060f };
    private static readonly float[] StackX = { 330f, 540f, 740f, 950f };

    private struct Slice { public int Stack, Tier; public float Y; public bool Dropped, Plated; public Color Col; }
    private struct Bot { public Vector2 Pos; public float Stun; public bool Active; }

    private readonly Slice[] _slices = new Slice[12]; // 4 stacks x 3 ingredients
    private readonly Bot[] _bots = new Bot[5];
    private Vector2 _pos;
    private int _platedBurgers;
    private float _invuln;

    public ChefStackerGame(GameDescriptor desc, ChefTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        BuildKitchen(ctx.Wave);
    }

    private void BuildKitchen(int wave)
    {
        _pos = new Vector2(640f, FloorY[3] - 18f);
        _platedBurgers = 0;
        _invuln = 1.2f;
        Color[] cols = { Palette.MarqueeAmber, Palette.SunsetCoral, Palette.PhosphorMint };
        int idx = 0;
        for (int s = 0; s < 4; s++)
        {
            for (int t = 0; t < 3; t++)
            {
                _slices[idx++] = new Slice { Stack = s, Tier = t, Y = FloorY[t] - 8f, Col = cols[t] };
            }
        }
        int bc = Math.Min(_bots.Length, 3 + wave);
        for (int i = 0; i < _bots.Length; i++)
            _bots[i] = new Bot { Pos = new Vector2(220f + i * 200f, FloorY[i % 2] - 18f), Active = i < bc };
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_invuln > 0f) _invuln -= dt;

        // Pepper stun burst
        if (inp.FirePressed)
        {
            ctx.Audio.PlaySfx(SfxId.Dash, 1.3f, 0.5f);
            ctx.Particles.SpawnSmoke(_pos, 10, 90f);
            for (int i = 0; i < _bots.Length; i++)
                if (_bots[i].Active && Vector2.Distance(_pos, _bots[i].Pos) < 125f)
                    _bots[i].Stun = 3.2f;
        }

        if (inp.DashPressed && ctx.TryTriggerDash(0.22f, 0.9f))
            ctx.Particles.SpawnShockwave(_pos, _theme.AccentCol, 55f, 0.25f, 3f);

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Mega Order: drops one full unplated ingredient per stack & stuns all bots!
            for (int i = 0; i < _bots.Length; i++) _bots[i].Stun = 5f;
            for (int i = 0; i < _slices.Length; i++)
                if (!_slices[i].Plated && !_slices[i].Dropped) { _slices[i].Dropped = true; ctx.AddScore(200, new Vector2(StackX[_slices[i].Stack], _slices[i].Y)); break; }
            ctx.Particles.SpawnExplosion(_pos, Palette.MarqueeAmber, Palette.PhosphorMint, 34, 280f, 160f);
        }

        float spd = (ctx.DashTimer > 0f ? 380f : 235f) * _theme.SpeedScale;
        _pos.X = Math.Clamp(_pos.X + inp.Move.X * spd * dt, 190f, 1090f);

        // Climb ladders smoothly
        bool onLadder = false;
        for (int l = 0; l < LadX.Length; l++)
            if (MathF.Abs(_pos.X - LadX[l]) < 26f) { onLadder = true; break; }

        if (onLadder && MathF.Abs(inp.Move.Y) > 0.15f)
        {
            _pos.Y = Math.Clamp(_pos.Y + inp.Move.Y * spd * dt, FloorY[0] - 18f, FloorY[3] - 18f);
        }
        else
        {
            // Snap gently to nearest girder tier
            float bestY = FloorY[0] - 18f;
            float bestD = float.MaxValue;
            for (int f = 0; f < 4; f++)
            {
                float d = MathF.Abs(_pos.Y - (FloorY[f] - 18f));
                if (d < bestD) { bestD = d; bestY = FloorY[f] - 18f; }
            }
            _pos.Y = Physics2D.MoveToward(_pos.Y, bestY, dt * 420f);
        }

        // Step over slices to drop them!
        int platedCount = 0;
        for (int i = 0; i < _slices.Length; i++)
        {
            ref Slice s = ref _slices[i];
            if (s.Plated) { platedCount++; continue; }
            float sx = StackX[s.Stack];
            if (!s.Dropped && MathF.Abs(_pos.X - sx) < 42f && MathF.Abs(_pos.Y - (s.Y - 12f)) < 26f)
            {
                s.Dropped = true;
                ctx.Audio.PlaySfx(SfxId.Pickup, 0.9f + s.Tier * 0.15f);
                ctx.AddScore(180, new Vector2(sx, s.Y));
            }
            if (s.Dropped)
            {
                s.Y += 340f * dt;
                // Crush chasing bots!
                for (int b = 0; b < _bots.Length; b++)
                {
                    if (_bots[b].Active && MathF.Abs(_bots[b].Pos.X - sx) < 48f && MathF.Abs(_bots[b].Pos.Y - s.Y) < 28f)
                    {
                        ctx.AddScore(600, _bots[b].Pos);
                        ctx.Audio.PlaySfx(SfxId.Explosion, 1.2f, 0.6f);
                        ctx.Particles.SpawnExplosion(_bots[b].Pos, Palette.MarqueeAmber, _theme.FoeCol, 18, 220f, 60f);
                        _bots[b].Pos = new Vector2(220f, FloorY[0] - 18f);
                    }
                }
                if (s.Y >= FloorY[4] - 14f - s.Tier * 14f)
                {
                    s.Y = FloorY[4] - 14f - s.Tier * 14f;
                    s.Plated = true;
                    s.Dropped = false;
                    platedCount++;
                }
            }
        }
        _platedBurgers = platedCount / 3;

        // Move bots
        for (int i = 0; i < _bots.Length; i++)
        {
            ref Bot b = ref _bots[i];
            if (!b.Active) continue;
            if (b.Stun > 0f) { b.Stun -= dt; continue; }
            Vector2 dir = Physics2D.SafeNormalize(_pos - b.Pos);
            b.Pos += dir * (92f + ctx.Wave * 14f) * _theme.SpeedScale * dt;
            if (_invuln <= 0f && ctx.DashTimer <= 0f && Physics2D.CircleCircle(_pos, 16f, b.Pos, 16f))
            {
                ctx.RegisterPlayerDamage(_pos);
                _invuln = 1.6f;
                _pos = new Vector2(640f, FloorY[3] - 18f);
            }
        }

        if (platedCount >= _slices.Length)
        {
            ctx.Wave++;
            ctx.AddScore(1500, _pos);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else BuildKitchen(ctx.Wave);
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.AccentCol);

        // Kitchen floors & plates
        for (int f = 0; f < 4; f++)
            Raylib.DrawRectangle(180, (int)FloorY[f], 920, 12, _theme.FloorCol);
        for (int s = 0; s < 4; s++)
            Raylib.DrawRectangleRounded(new Rectangle(StackX[s] - 58, FloorY[4], 116, 12), 0.4f, 4, Palette.WarmIvory);

        // Ladders
        foreach (float lx in LadX)
        {
            Raylib.DrawLineEx(new Vector2(lx - 12, FloorY[0]), new Vector2(lx - 12, FloorY[3]), 3f, Palette.ElectricCobalt);
            Raylib.DrawLineEx(new Vector2(lx + 12, FloorY[0]), new Vector2(lx + 12, FloorY[3]), 3f, Palette.ElectricCobalt);
            for (float ry = FloorY[0] + 14; ry < FloorY[3]; ry += 18)
                Raylib.DrawLineEx(new Vector2(lx - 12, ry), new Vector2(lx + 12, ry), 2f, Palette.WarmIvory);
        }

        // Gourmet Burger slices (bun, patty, crisp lettuce)
        for (int i = 0; i < _slices.Length; i++)
        {
            ref readonly Slice s = ref _slices[i];
            Rectangle sr = new(StackX[s.Stack] - 46, s.Y - 12, 92, 14);
            Raylib.DrawRectangleRounded(sr, 0.45f, 6, s.Col);
            Raylib.DrawRectangleRoundedLinesEx(sr, 0.45f, 6, 1.4f, Palette.CabinetVoid);
            if (s.Tier == 0) // Sesame seeds on top bun
            {
                for (int k = -26; k <= 26; k += 18)
                    Raylib.DrawCircle((int)(StackX[s.Stack] + k), (int)(s.Y - 7), 2f, Palette.WarmIvory);
            }
        }

        // Chasing Food Bots (HD Chili-Cyborg Sprite + Stun Stars!)
        for (int i = 0; i < _bots.Length; i++)
        {
            if (!_bots[i].Active) continue;
            float face = _pos.X >= _bots[i].Pos.X ? 1f : -1f;
            SpriteRenderer2D.DrawCharacter(
                ctx.Assets,
                "spr_food_bot",
                _bots[i].Pos + new Vector2(0, 18f),
                heightPx: 64f,
                facing: face,
                accentColor: _theme.FoeCol,
                time: ctx.ElapsedSeconds + i * 0.5f,
                isMoving: _bots[i].Stun <= 0f,
                stunned: _bots[i].Stun > 0f,
                tintStrength: 0.10f);
        }

        // Master Chef Hero Sprite!
        float chefFace = ctx.Input.P1.Move.X < -0.1f ? -1f : 1f;
        SpriteRenderer2D.DrawCharacter(
            ctx.Assets,
            "spr_chef_hero",
            _pos + new Vector2(0, 18f),
            heightPx: 74f,
            facing: chefFace,
            accentColor: _theme.HeroCol,
            time: ctx.ElapsedSeconds,
            isMoving: ctx.Input.P1.Move.LengthSquared() > 0.05f,
            tintStrength: 0.08f,
            showGroundRing: true);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Burgers Plated: {_platedBurgers}/4 · Stage {ctx.Wave}/3", $"Burger Selesai: {_platedBurgers}/4 · Tahap {ctx.Wave}/3");
}
