using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Skyline Crossing (Hyperway Hopper Reborn) — Frogger inspired neon highway &amp; plasma river
/// hopper with Leap Dash, Chrono-Slow Ultimate, and 5 illuminated arrival docks.
/// </summary>
public sealed class SkylineCrossingGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private struct LaneObj { public float X, W, Speed; public int Lane; public bool IsLog; public Color Color; }

    private const int LaneCount = 11;
    private const float LaneH = 54f;
    private const float TopY = 74f;

    private readonly List<LaneObj> _objs = new(48);
    private readonly bool[] _docks = new bool[5];
    private int _col, _row;
    private Vector2 _visualPos;
    private float _chronoTimer;
    private float _hopCooldown;

    public SkylineCrossingGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        Array.Clear(_docks);
        ResetFrog();
        BuildLanes(ctx.Wave);
    }

    private void ResetFrog()
    {
        _col = 10;
        _row = LaneCount - 1;
        _visualPos = GridPos(_col, _row);
    }

    private static Vector2 GridPos(int col, int row) => new(90f + col * 55f, TopY + row * LaneH + LaneH * 0.5f);

    private void BuildLanes(int wave)
    {
        _objs.Clear();
        float boost = 1f + (wave - 1) * 0.22f;
        // Rows 1..4 = Plasma River Logs; Row 5 = Median; Rows 6..9 = Cyber Highway Vehicles
        for (int row = 1; row <= 4; row++)
        {
            float spd = ((row & 1) == 0 ? 120f : -145f) * boost;
            float w = row == 2 ? 175f : 135f;
            for (int k = 0; k < 4; k++)
                _objs.Add(new LaneObj { Lane = row, X = k * 340f + row * 40f, W = w, Speed = spd, IsLog = true, Color = Palette.AmberDeep });
        }
        Color[] carCols = { Palette.CandyRed, Palette.ElectricCobalt, Palette.SunsetCoral, Palette.RoyalViolet };
        for (int row = 6; row <= 9; row++)
        {
            float spd = ((row & 1) == 0 ? -190f : 165f + (row - 6) * 28f) * boost;
            float w = row == 7 ? 120f : 78f;
            for (int k = 0; k < 4; k++)
                _objs.Add(new LaneObj { Lane = row, X = k * 330f + row * 55f, W = w, Speed = spd, IsLog = false, Color = carCols[row - 6] });
        }
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_hopCooldown > 0f) _hopCooldown -= dt;
        if (_chronoTimer > 0f) _chronoTimer -= dt;

        float worldScale = _chronoTimer > 0f ? 0.35f : 1f;

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _chronoTimer = 5.5f;
            ctx.Particles.SpawnShockwave(_visualPos, Palette.ElectricCobalt, 220f, 0.45f, 5f);
        }

        int step = (inp.DashPressed && ctx.TryTriggerDash(0.18f, 1.0f)) ? 2 : 1;
        if (_hopCooldown <= 0f)
        {
            bool moved = false;
            if (inp.UpPressed) { _row = Math.Max(0, _row - step); moved = true; }
            else if (inp.DownPressed) { _row = Math.Min(LaneCount - 1, _row + 1); moved = true; }
            else if (inp.LeftPressed) { _col = Math.Max(0, _col - step); moved = true; }
            else if (inp.RightPressed) { _col = Math.Min(20, _col + step); moved = true; }
            else if (step == 2) { _row = Math.Max(0, _row - 2); moved = true; }

            if (moved)
            {
                _hopCooldown = 0.11f;
                ctx.Audio.PlaySfx(SfxId.Jump, 1.15f, 0.5f);
                ctx.Particles.SpawnHitSparks(_visualPos, Palette.PhosphorMint, 6, 120f);
                if (inp.UpPressed) ctx.AddScore(25, null, false);
            }
        }

        // Advance lane traffic & logs
        for (int i = 0; i < _objs.Count; i++)
        {
            var o = _objs[i];
            o.X += o.Speed * worldScale * dt;
            if (o.Speed > 0 && o.X > GameContext.Width + 60f) o.X = -o.W - 40f;
            if (o.Speed < 0 && o.X + o.W < -60f) o.X = GameContext.Width + 40f;
            _objs[i] = o;
        }

        Vector2 target = GridPos(_col, _row);
        _visualPos = Vector2.Lerp(_visualPos, target, MathF.Min(1f, dt * 22f));

        // Check river riding or highway collision
        if (_row >= 1 && _row <= 4)
        {
            bool onLog = false;
            for (int i = 0; i < _objs.Count; i++)
            {
                var o = _objs[i];
                if (o.Lane != _row || !o.IsLog) continue;
                if (_visualPos.X >= o.X - 10f && _visualPos.X <= o.X + o.W + 10f)
                {
                    onLog = true;
                    _visualPos.X += o.Speed * worldScale * dt;
                    _col = Math.Clamp((int)MathF.Round((_visualPos.X - 90f) / 55f), 0, 20);
                    break;
                }
            }
            if (!onLog && ctx.DashTimer <= 0f)
            {
                ctx.RegisterPlayerDamage(_visualPos);
                ResetFrog();
            }
        }
        else if (_row >= 6 && _row <= 9)
        {
            for (int i = 0; i < _objs.Count; i++)
            {
                var o = _objs[i];
                if (o.Lane != _row || o.IsLog) continue;
                if (_visualPos.X + 14f > o.X && _visualPos.X - 14f < o.X + o.W && ctx.DashTimer <= 0f)
                {
                    ctx.RegisterPlayerDamage(_visualPos);
                    ResetFrog();
                    break;
                }
            }
        }
        else if (_row == 0)
        {
            int dockIdx = Math.Clamp((int)((_visualPos.X - 120f) / 210f), 0, 4);
            if (!_docks[dockIdx])
            {
                _docks[dockIdx] = true;
                ctx.AddScore(600, _visualPos);
                ctx.Audio.PlaySfx(SfxId.PowerUp);
                ctx.Particles.SpawnExplosion(_visualPos, Palette.PhosphorMint, Palette.MarqueeAmber, 26, 220f, 75f);
                if (_docks.All(d => d))
                {
                    ctx.Wave++;
                    if (ctx.Wave > 2) ctx.TriggerVictory();
                    else { Array.Clear(_docks); BuildLanes(ctx.Wave); }
                }
            }
            ResetFrog();
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        // Goal bay
        Raylib.DrawRectangle(0, (int)TopY, GameContext.Width, (int)LaneH, Palette.AnodizedSteel);
        for (int d = 0; d < 5; d++)
        {
            Rectangle dr = new(165 + d * 210, TopY + 6, 90, LaneH - 12);
            Color dc = _docks[d] ? Palette.PhosphorMint : Palette.PanelElevated;
            Raylib.DrawRectangleRounded(dr, 0.25f, 6, Palette.WithAlpha(dc, _docks[d] ? (byte)200 : (byte)130));
            Raylib.DrawRectangleRoundedLinesEx(dr, 0.25f, 6, 2f, _docks[d] ? Palette.WarmIvory : Palette.MarqueeAmber);
        }

        // Plasma River (lanes 1..4)
        Raylib.DrawRectangle(0, (int)(TopY + LaneH), GameContext.Width, (int)(LaneH * 4), new Color(16, 40, 74, 255));
        // Safe median (lane 5) & start (lane 10)
        Raylib.DrawRectangle(0, (int)(TopY + LaneH * 5), GameContext.Width, (int)LaneH, Palette.AnodizedSteel);
        Raylib.DrawRectangle(0, (int)(TopY + LaneH * 10), GameContext.Width, (int)LaneH, Palette.AnodizedSteel);
        // Cyber Highway (lanes 6..9)
        Raylib.DrawRectangle(0, (int)(TopY + LaneH * 6), GameContext.Width, (int)(LaneH * 4), new Color(22, 24, 34, 255));
        for (int r = 7; r <= 9; r++)
        {
            int ly = (int)(TopY + r * LaneH);
            for (int x = 0; x < GameContext.Width; x += 64)
                Raylib.DrawRectangle(x, ly - 2, 32, 3, Palette.WithAlpha(Palette.MarqueeAmber, 95));
        }

        // Draw logs & hover-vehicles
        foreach (var o in _objs)
        {
            float y = TopY + o.Lane * LaneH + 9f;
            Rectangle r = new(o.X, y, o.W, LaneH - 18f);
            Raylib.DrawRectangleRounded(r, 0.3f, 6, o.Color);
            if (!o.IsLog)
            {
                float headX = o.Speed > 0 ? o.X + o.W - 8f : o.X + 2f;
                Raylib.DrawRectangle((int)headX, (int)(y + 6), 6, 24, Palette.MarqueeAmber);
            }
            else
            {
                Raylib.DrawRectangleRoundedLinesEx(r, 0.3f, 6, 1.5f, Palette.MarqueeAmber);
            }
        }

        // Hopper bot
        Raylib.DrawCircleV(_visualPos, 20f, Palette.WithAlpha(Palette.PhosphorMint, 55));
        Raylib.DrawCircleV(_visualPos, 15f, Palette.PhosphorMint);
        Raylib.DrawCircleV(_visualPos + new Vector2(-5, -6), 3.5f, Palette.WarmIvory);
        Raylib.DrawCircleV(_visualPos + new Vector2(5, -6), 3.5f, Palette.WarmIvory);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx)
    {
        int filled = _docks.Count(d => d);
        return Localization.Pick($"Docks Secured: {filled}/5", $"Dermaga Aman: {filled}/5");
    }
}
