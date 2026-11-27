using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.ThreeD;

public sealed record PolyFighter3DTheme(string P1Name, string P2Name, Color SkyTop, Color FloorRing, Color P1Tint, Color P2Tint, string ModelKey = "fighter_cyber");

/// <summary>
/// Poly Fighters 3D (Iron Arena 3D Reborn) — Tekken-inspired TRUE 3D arena fighter
/// powered by the Blender MCP sculpted &amp; rigged fighter_cyber.glb model!
/// </summary>
public sealed class PolyFighters3DGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly PolyFighter3DTheme _theme;

    private Vector3 _p1Pos, _p2Pos;
    private float _p1Hp, _p2Hp, _p1Atk, _p2Atk, _p1Cd, _p2Cd, _p1Lunge, _p2Lunge, _aiTimer;
    private int _p1Rounds, _p2Rounds;
    private Camera3D _cam;
    private readonly Random _rng = new(909);

    public PolyFighters3DGame(GameDescriptor descriptor, PolyFighter3DTheme? theme = null)
    {
        Descriptor = descriptor;
        _theme = theme ?? new PolyFighter3DTheme("P1 · IRON STRIKER", "P2 · CRIMSON VORTEX",
            new Color(18, 24, 48, 255), Palette.MarqueeAmber, Palette.WarmIvory, new Color(255, 165, 175, 255));
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 2, twoPlayer: ctx.TwoPlayerMode);
        _p1Rounds = _p2Rounds = 0;
        ResetRound();
        _cam = new Camera3D
        {
            Position = new Vector3(0f, 3.8f, 8.6f),
            Target = new Vector3(0f, 1.1f, 0f),
            Up = Vector3.UnitY,
            FovY = 42f,
            Projection = CameraProjection.Perspective
        };
    }

    private void ResetRound()
    {
        _p1Pos = new Vector3(-2.4f, 0f, 0f);
        _p2Pos = new Vector3(2.4f, 0f, 0f);
        _p1Hp = _p2Hp = 100f;
        _p1Atk = _p2Atk = _p1Cd = _p2Cd = _p1Lunge = _p2Lunge = 0f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp1 = ctx.Input.P1;
        if (_p1Cd > 0f) _p1Cd -= dt;
        if (_p2Cd > 0f) _p2Cd -= dt;
        if (_p1Atk > 0f) _p1Atk -= dt;
        if (_p2Atk > 0f) _p2Atk -= dt;
        _p1Lunge = Physics2D.MoveToward(_p1Lunge, 0f, dt * 6f);
        _p2Lunge = Physics2D.MoveToward(_p2Lunge, 0f, dt * 6f);

        // Move P1 in 3D ring (X = forward/back, Z = sidestep)
        float spd = ctx.DashTimer > 0f ? 7.8f : 4.2f;
        _p1Pos.X = Math.Clamp(_p1Pos.X + inp1.Move.X * spd * dt, -5.2f, 5.2f);
        _p1Pos.Z = Math.Clamp(_p1Pos.Z + inp1.Move.Y * spd * 0.75f * dt, -3.2f, 3.2f);

        if (inp1.DashPressed && ctx.TryTriggerDash(0.20f, 0.85f))
            _p1Pos.X += MathF.Sign(_p2Pos.X - _p1Pos.X) * 1.4f;

        if ((inp1.FirePressed || inp1.AltPressed) && _p1Cd <= 0f)
        {
            bool heavy = inp1.AltPressed;
            _p1Atk = 0.24f;
            _p1Cd = heavy ? 0.42f : 0.26f;
            _p1Lunge = 0.65f;
            if (Vector3.Distance(_p1Pos, _p2Pos) < 2.35f)
            {
                float dmg = heavy ? 18f : 11f;
                _p2Hp = MathF.Max(0f, _p2Hp - dmg);
                _p2Pos.X = Math.Clamp(_p2Pos.X + MathF.Sign(_p2Pos.X - _p1Pos.X) * 0.65f, -5.2f, 5.2f);
                ctx.Audio.PlaySfx(heavy ? SfxId.HitHeavy : SfxId.HitLight);
                ctx.CameraFx.Hitstop(heavy ? 0.05f : 0.025f);
                ctx.CameraFx.AddTrauma(heavy ? 0.42f : 0.20f);
                Vector2 scr = Raylib.GetWorldToScreen(_p2Pos + new Vector3(0, 1.3f, 0), _cam);
                ctx.Particles.SpawnHitSparks(scr, Palette.MarqueeAmber, 16, 260f);
                ctx.AddScore((int)dmg * 20, scr - new Vector2(0, 26));
            }
            else ctx.Audio.PlaySfx(SfxId.Dash, 1.4f, 0.35f);
        }

        if (inp1.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _p1Lunge = 1.1f;
            _p2Hp = MathF.Max(0f, _p2Hp - 34f);
            Vector2 scr = Raylib.GetWorldToScreen(_p2Pos + new Vector3(0, 1.3f, 0), _cam);
            ctx.Particles.SpawnExplosion(scr, Palette.MarqueeAmber, Palette.ElectricCobalt, 38, 300f, 150f);
            ctx.AddScore(650, scr);
        }

        // P2 (2P Local or 3D AI)
        if (ctx.TwoPlayerMode)
        {
            var inp2 = ctx.Input.P2;
            _p2Pos.X = Math.Clamp(_p2Pos.X + inp2.Move.X * 4.2f * dt, -5.2f, 5.2f);
            _p2Pos.Z = Math.Clamp(_p2Pos.Z + inp2.Move.Y * 3.2f * dt, -3.2f, 3.2f);
            if ((inp2.FirePressed || inp2.AltPressed) && _p2Cd <= 0f)
                ExecuteP2Attack(ctx, inp2.AltPressed);
        }
        else
        {
            Vector3 toP1 = _p1Pos - _p2Pos;
            float dist = toP1.Length();
            if (dist > 1.95f) _p2Pos += Vector3.Normalize(toP1) * 3.2f * dt;
            _aiTimer -= dt;
            if (_aiTimer <= 0f)
            {
                _aiTimer = 0.55f + (float)_rng.NextDouble() * 0.45f;
                if (dist < 2.25f && _p2Cd <= 0f)
                    ExecuteP2Attack(ctx, _rng.NextDouble() < 0.35);
            }
        }

        // Dynamic tracking 3D camera
        Vector3 mid = (_p1Pos + _p2Pos) * 0.5f;
        float sep = Math.Clamp(Vector3.Distance(_p1Pos, _p2Pos), 2.5f, 9f);
        _cam.Target = Vector3.Lerp(_cam.Target, mid + new Vector3(0, 1.15f, 0), dt * 6f);
        _cam.Position = Vector3.Lerp(_cam.Position, new Vector3(mid.X * 0.55f, 3.1f + sep * 0.16f, 6.2f + sep * 0.52f), dt * 5f);

        if (_p2Hp <= 0f)
        {
            _p1Rounds++;
            ctx.Wave = _p1Rounds + 1;
            ctx.AddScore(2000, new Vector2(640, 260));
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (_p1Rounds >= 2) ctx.TriggerVictory();
            else ResetRound();
        }
        else if (_p1Hp <= 0f)
        {
            _p2Rounds++;
            ctx.RegisterPlayerDamage(new Vector2(480, 360));
            if (_p2Rounds >= 2) ctx.TriggerGameOver();
            else ResetRound();
        }
    }

    private void ExecuteP2Attack(GameContext ctx, bool heavy)
    {
        _p2Atk = 0.24f;
        _p2Cd = heavy ? 0.55f : 0.36f;
        _p2Lunge = 0.65f;
        if (Vector3.Distance(_p1Pos, _p2Pos) < 2.25f && ctx.DashTimer <= 0f)
        {
            _p1Hp = MathF.Max(0f, _p1Hp - (heavy ? 14f : 8f));
            ctx.Audio.PlaySfx(SfxId.HitLight, 0.8f);
            ctx.CameraFx.AddTrauma(0.32f);
            Vector2 scr = Raylib.GetWorldToScreen(_p1Pos + new Vector3(0, 1.3f, 0), _cam);
            ctx.Particles.SpawnHitSparks(scr, Palette.CandyRed, 12, 220f);
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 340, _theme.SkyTop, Palette.CabinetVoid);

        Raylib.BeginMode3D(_cam);

        // Illuminated 3D Octagon Dojo Stage
        Raylib.DrawCylinder(new Vector3(0, -0.35f, 0), 7.2f, 7.6f, 0.35f, 8, Palette.AnodizedSteel);
        Raylib.DrawCylinderWires(new Vector3(0, -0.34f, 0), 7.22f, 7.62f, 0.36f, 8, _theme.FloorRing);
        Raylib.DrawGrid(16, 1.0f);

        // Corner neon dojo pillars
        for (int p = 0; p < 4; p++)
        {
            float ang = p * MathF.PI * 0.5f + MathF.PI * 0.25f;
            Vector3 pp = new(MathF.Cos(ang) * 6.5f, 1.8f, MathF.Sin(ang) * 6.5f);
            Raylib.DrawCube(pp, 0.35f, 3.6f, 0.35f, Palette.CabinetIndigo);
            Raylib.DrawCubeWires(pp, 0.38f, 3.62f, 0.38f, _theme.FloorRing);
        }

        // Render Blender MCP 3D Fighters facing each other!
        float yaw1 = MathF.Atan2(_p2Pos.X - _p1Pos.X, _p2Pos.Z - _p1Pos.Z) * (180f / MathF.PI);
        float yaw2 = yaw1 + 180f;
        float bob1 = MathF.Abs(MathF.Sin(ctx.ElapsedSeconds * 5.2f)) * 0.08f;
        float bob2 = MathF.Abs(MathF.Cos(ctx.ElapsedSeconds * 4.8f)) * 0.08f;

        Vector3 dir12 = Vector3.Normalize(_p2Pos - _p1Pos + new Vector3(0.001f, 0, 0));
        Vector3 drawP1 = _p1Pos + dir12 * _p1Lunge + new Vector3(0, bob1, 0);
        Vector3 drawP2 = _p2Pos - dir12 * _p2Lunge + new Vector3(0, bob2, 0);

        if (ctx.Assets.TryGetModel(_theme.ModelKey, out Model fighter))
        {
            Raylib.DrawModelEx(fighter, drawP1, Vector3.UnitY, yaw1, Vector3.One * 1.15f, _theme.P1Tint);
            Raylib.DrawModelEx(fighter, drawP2, Vector3.UnitY, yaw2, Vector3.One * 1.15f, _theme.P2Tint);
        }
        else
        {
            Raylib.DrawCube(drawP1 + Vector3.UnitY, 0.7f, 1.8f, 0.5f, Palette.ElectricCobalt);
            Raylib.DrawCube(drawP2 + Vector3.UnitY, 0.7f, 1.8f, 0.5f, Palette.CandyRed);
        }

        // Ground rings & active strike spheres
        Raylib.DrawCircle3D(_p1Pos + new Vector3(0, 0.04f, 0), 0.75f, Vector3.UnitX, 90f, Palette.ElectricCobalt);
        Raylib.DrawCircle3D(_p2Pos + new Vector3(0, 0.04f, 0), 0.75f, Vector3.UnitX, 90f, Palette.CandyRed);
        if (_p1Atk > 0f) Raylib.DrawSphere(drawP1 + dir12 * 1.1f + new Vector3(0, 1.25f, 0), 0.35f, Palette.WithAlpha(Palette.MarqueeAmber, 180));
        if (_p2Atk > 0f) Raylib.DrawSphere(drawP2 - dir12 * 1.1f + new Vector3(0, 1.25f, 0), 0.35f, Palette.WithAlpha(Palette.CandyRed, 180));

        Raylib.EndMode3D();

        // 3D Arena Health Bars
        Raylib.DrawTextEx(ctx.Assets.DisplayFont, _theme.P1Name, new Vector2(70, 66), 24, 1.2f, Palette.WarmIvory);
        DrawHelpers.DrawProgressBar(new Rectangle(70, 96, 400, 18), _p1Hp / 100f, Palette.ElectricCobalt, Palette.AnodizedSteel, Palette.HairlineBorder);
        Raylib.DrawTextEx(ctx.Assets.DisplayFont, _theme.P2Name, new Vector2(GameContext.Width - 285, 66), 24, 1.2f, Palette.WarmIvory);
        DrawHelpers.DrawProgressBar(new Rectangle(GameContext.Width - 470, 96, 400, 18), _p2Hp / 100f, Palette.CandyRed, Palette.AnodizedSteel, Palette.HairlineBorder);
        DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, "3D KO", 640, 74, 34, 2f, Palette.MarqueeAmber);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"3D Iron Ring · Rounds {_p1Rounds}-{_p2Rounds}", $"Arena 3D · Ronde {_p1Rounds}-{_p2Rounds}");
}
