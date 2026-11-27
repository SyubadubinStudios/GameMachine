using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Extended;

public sealed record PyramidTheme(Color TopUnlit, Color TopLit, Color LeftFace, Color RightFace, Color HeroCol, Color OrbCol, float SpeedScale = 1f);

/// <summary>
/// Isometric Cube Pyramid Hopper (Q*Bert Reborn archetype).
/// Hop across a 7-row glowing pyramid to light every cube face while dodging rolling orbs and coiled chasers.
/// </summary>
public sealed class PyramidHopperGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly PyramidTheme _theme;

    private const int PyramidRows = 7;
    private const float TileW = 76f;
    private const float TileH = 44f;

    private struct Hazard { public int Row, Col; public float StepTimer; public bool Active; }

    private readonly bool[,] _lit = new bool[PyramidRows, PyramidRows];
    private readonly Hazard[] _hazards = new Hazard[6];
    private int _row, _col, _litCount, _totalTiles;
    private Vector2 _visualPos;
    private float _hopCd, _spawnTimer, _invuln;
    private readonly Random _rng = new(1404);

    public PyramidHopperGame(GameDescriptor desc, PyramidTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        ResetPyramid();
    }

    private void ResetPyramid()
    {
        Array.Clear(_lit);
        Array.Clear(_hazards);
        _totalTiles = PyramidRows * (PyramidRows + 1) / 2;
        _litCount = 0;
        _row = 0; _col = 0;
        _visualPos = CubeTop(0, 0);
        _lit[0, 0] = true;
        _litCount = 1;
        _spawnTimer = 1.4f;
        _invuln = 1.2f;
    }

    private static Vector2 CubeTop(int r, int c)
    {
        float cx = GameContext.Width * 0.5f + (c - r * 0.5f) * TileW;
        float cy = 148f + r * (TileH * 1.42f);
        return new Vector2(cx, cy);
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        if (_hopCd > 0f) _hopCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.22f, 1.0f))
        {
            // Warp jump safely back to summit!
            _row = 0; _col = 0;
            ctx.Particles.SpawnShockwave(_visualPos, _theme.TopLit, 60f, 0.28f, 3f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Prism Flash lights an entire row & clears all falling orbs!
            Array.Clear(_hazards);
            for (int c = 0; c <= _row; c++)
                LightTile(ctx, _row, c);
            ctx.Particles.SpawnExplosion(_visualPos, _theme.TopLit, Palette.MarqueeAmber, 38, 300f, 180f);
        }

        if (_hopCd <= 0f)
        {
            int nr = _row, nc = _col;
            bool hopped = false;
            if (inp.UpPressed)    { nr--; nc = Math.Clamp(nc - 1, 0, Math.Max(0, nr)); hopped = true; }
            else if (inp.RightPressed) { nr++; nc++; hopped = true; }
            else if (inp.DownPressed)  { nr++; hopped = true; }
            else if (inp.LeftPressed)  { nr--; hopped = true; }

            if (hopped)
            {
                _hopCd = 0.16f;
                if (nr < 0 || nr >= PyramidRows || nc < 0 || nc > nr)
                {
                    // Safe edge bounce if dashing, otherwise fall damage
                    if (ctx.DashTimer <= 0f)
                    {
                        ctx.RegisterPlayerDamage(_visualPos);
                        _row = 0; _col = 0;
                        _invuln = 1.4f;
                    }
                }
                else
                {
                    _row = nr; _col = nc;
                    ctx.Audio.PlaySfx(SfxId.Jump, 1.15f, 0.55f);
                    LightTile(ctx, _row, _col);
                }
            }
        }

        _visualPos = Vector2.Lerp(_visualPos, CubeTop(_row, _col), MathF.Min(1f, dt * 18f));

        // Spawn bouncing pyramid orbs
        _spawnTimer -= dt;
        if (_spawnTimer <= 0f)
        {
            _spawnTimer = MathF.Max(0.75f, (1.85f - ctx.Wave * 0.2f) / _theme.SpeedScale);
            for (int i = 0; i < _hazards.Length; i++)
            {
                if (_hazards[i].Active) continue;
                _hazards[i] = new Hazard { Row = 0, Col = 0, StepTimer = 0.55f, Active = true };
                break;
            }
        }

        for (int i = 0; i < _hazards.Length; i++)
        {
            ref Hazard h = ref _hazards[i];
            if (!h.Active) continue;
            h.StepTimer -= dt * _theme.SpeedScale;
            if (h.StepTimer <= 0f)
            {
                h.StepTimer = MathF.Max(0.32f, 0.62f - ctx.Wave * 0.06f);
                h.Row++;
                if (_rng.NextDouble() < 0.5) h.Col++;
                if (h.Row >= PyramidRows) { h.Active = false; continue; }
            }
            if (h.Row == _row && h.Col == _col && _invuln <= 0f && ctx.DashTimer <= 0f)
            {
                h.Active = false;
                ctx.RegisterPlayerDamage(_visualPos);
                _invuln = 1.6f;
            }
        }

        if (_litCount >= _totalTiles)
        {
            ctx.Wave++;
            ctx.AddScore(1400, _visualPos);
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else ResetPyramid();
        }
    }

    private void LightTile(GameContext ctx, int r, int c)
    {
        if (r < 0 || r >= PyramidRows || c < 0 || c > r || _lit[r, c]) return;
        _lit[r, c] = true;
        _litCount++;
        Vector2 p = CubeTop(r, c);
        ctx.AddScore(120, p - new Vector2(0, 18));
        ctx.Particles.SpawnHitSparks(p, _theme.TopLit, 10, 180f);
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, _theme.TopLit);

        for (int r = 0; r < PyramidRows; r++)
        {
            for (int c = 0; c <= r; c++)
            {
                Vector2 top = CubeTop(r, c);
                float hw = TileW * 0.5f, hh = TileH * 0.5f, depth = 32f;
                Vector2 pTop = top + new Vector2(0, -hh);
                Vector2 pRight = top + new Vector2(hw, 0);
                Vector2 pBot = top + new Vector2(0, hh);
                Vector2 pLeft = top + new Vector2(-hw, 0);

                Color topCol = _lit[r, c] ? _theme.TopLit : _theme.TopUnlit;
                Raylib.DrawTriangle(pTop, pLeft, pBot, topCol);
                Raylib.DrawTriangle(pTop, pBot, pRight, topCol);
                // Left extruded wall
                Raylib.DrawTriangle(pLeft, pLeft + new Vector2(0, depth), pBot + new Vector2(0, depth), _theme.LeftFace);
                Raylib.DrawTriangle(pLeft, pBot + new Vector2(0, depth), pBot, _theme.LeftFace);
                // Right extruded wall
                Raylib.DrawTriangle(pBot, pBot + new Vector2(0, depth), pRight + new Vector2(0, depth), _theme.RightFace);
                Raylib.DrawTriangle(pBot, pRight + new Vector2(0, depth), pRight, _theme.RightFace);

                Raylib.DrawLineEx(pTop, pRight, 1.5f, Palette.WithAlpha(Palette.WarmIvory, 95));
                Raylib.DrawLineEx(pRight, pBot, 1.5f, Palette.WithAlpha(Palette.WarmIvory, 95));
                Raylib.DrawLineEx(pBot, pLeft, 1.5f, Palette.WithAlpha(Palette.WarmIvory, 95));
                Raylib.DrawLineEx(pLeft, pTop, 1.5f, Palette.WithAlpha(Palette.WarmIvory, 95));
            }
        }

        // Pyramid Imp Hazards (HD Monster Sprites)
        for (int i = 0; i < _hazards.Length; i++)
        {
            if (!_hazards[i].Active) continue;
            Vector2 hp = CubeTop(_hazards[i].Row, _hazards[i].Col) - new Vector2(0, 18);
            SpriteRenderer2D.DrawCenteredSprite(
                ctx.Assets,
                "spr_dungeon_monster",
                hp,
                sizePx: 44f,
                facing: (i & 1) == 0 ? 1f : -1f,
                accentColor: _theme.OrbCol,
                time: ctx.ElapsedSeconds + i * 0.5f,
                hoverBob: true,
                tintStrength: 0.24f);
        }

        // Isometric Hero Hopper Sprite
        Vector2 heroP = _visualPos - new Vector2(0, 24);
        SpriteRenderer2D.DrawCenteredSprite(
            ctx.Assets,
            "spr_dungeon_hero",
            heroP,
            sizePx: 60f,
            facing: ctx.Input.P1.Move.X < -0.1f ? -1f : 1f,
            accentColor: _theme.HeroCol,
            time: ctx.ElapsedSeconds,
            hoverBob: true,
            tintStrength: 0.12f,
            showAuraRing: false);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Tiles Lit: {_litCount}/{_totalTiles} · Stage {ctx.Wave}/3", $"Ubin Menyala: {_litCount}/{_totalTiles} · Tahap {ctx.Wave}/3");
}
