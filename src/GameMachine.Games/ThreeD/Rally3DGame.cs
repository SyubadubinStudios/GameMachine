using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.ThreeD;

public sealed record Rally3DTheme(
    Color SkyTop,
    Color SkyHorizon,
    Color TrackColor,
    Color TerrainColor,
    Color PropTrunk,
    Color PropTop,
    Color DustColor,
    Color CarTint,
    float GoalDistance);

/// <summary>
/// TRUE 3D Off-Road Rally Racing Engine (Sega Rally / Dirt 3D Reborn) starring the Blender MCP rally_4x4.glb!
/// Features sweeping dirt/snow/canyon stages, elevation jump crests, billowing drift dust, checkpoints &amp; 4x4 Turbo Overdrive.
/// </summary>
public sealed class Rally3DGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly Rally3DTheme _theme;

    private struct HazardBoulder { public float X, Z; public bool IsJumpRamp; }

    private readonly HazardBoulder[] _hazards = new HazardBoulder[10];
    private float _carX, _carY, _velY, _speed, _dist, _tilt, _turbo, _timeLeft;
    private Camera3D _cam;
    private readonly Random _rng = new(1909);

    public Rally3DGame(GameDescriptor desc, Rally3DTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        _carX = 0f; _carY = 0f; _velY = 0f; _speed = 42f; _dist = 0f; _tilt = 0f; _turbo = 0f; _timeLeft = 58f;
        for (int i = 0; i < _hazards.Length; i++)
        {
            _hazards[i] = new HazardBoulder
            {
                X = -3.8f + (i % 3) * 3.8f,
                Z = 40f + i * 32f,
                IsJumpRamp = (i % 3 == 0)
            };
        }
        _cam = new Camera3D
        {
            Position = new Vector3(0, 3.8f, -7.8f),
            Target = new Vector3(0, 1.3f, 16f),
            Up = Vector3.UnitY,
            FovY = 58f,
            Projection = CameraProjection.Perspective
        };
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _timeLeft -= dt;
        if (_turbo > 0f) _turbo -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.45f, 1.3f))
            _speed = MathF.Min(112f, _speed + 24f);

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _turbo = 4.5f;
            _speed = 122f;
            ctx.Particles.SpawnExplosion(new Vector2(640, 560), Palette.MarqueeAmber, _theme.DustColor, 34, 280f, 160f);
        }

        float maxSpd = _turbo > 0f ? 122f : (ctx.DashTimer > 0f ? 102f : 82f);
        _speed = Math.Clamp(_speed + (inp.Move.Y > 0.35f ? -58f : 30f) * dt, 22f, maxSpd);

        float curve = MathF.Sin(_dist * 0.011f) * 2.6f;
        float steer = inp.Move.X;
        _carX = Math.Clamp(_carX + (steer * 13.5f - curve * (_speed / 92f) * 2.3f) * dt, -5.8f, 5.8f);
        _tilt = Physics2D.MoveToward(_tilt, steer * 18f, dt * 72f);

        // Jump physics over rally crests
        if (_carY > 0f || _velY > 0f)
        {
            _carY += _velY * dt;
            _velY -= 26f * dt;
            if (_carY <= 0f) { _carY = 0f; _velY = 0f; ctx.CameraFx.AddTrauma(0.22f); }
        }

        // Billowing off-road dust / snow plume!
        if (_carY <= 0.1f && _speed > 38f)
        {
            ctx.Particles.Emit(new Vector2(640 + _carX * 30f, 575f), new Vector2(-steer * 95f, -55f),
                _theme.DustColor, Palette.WithAlpha(_theme.DustColor, 0), 0.35f, 7f, 0.93f, 40f, ParticleShape.Circle);
        }

        _dist += _speed * dt;
        ctx.Score = Math.Max(ctx.Score, (int)(_dist * 2.6f));
        ctx.Wave = Math.Min(3, 1 + (int)(_dist / (_theme.GoalDistance / 3f)));
        ctx.UltimateCharge = MathF.Min(100f, ctx.UltimateCharge + dt * (_speed * 0.09f));

        for (int i = 0; i < _hazards.Length; i++)
        {
            ref HazardBoulder h = ref _hazards[i];
            h.Z -= _speed * dt;
            if (h.Z < 2.2f && h.Z > -2.0f && MathF.Abs(h.X - _carX) < 1.9f && _carY < 0.7f)
            {
                if (h.IsJumpRamp)
                {
                    _velY = 10.5f;
                    _speed = MathF.Min(118f, _speed + 16f);
                    ctx.AddScore(350, new Vector2(640, 420));
                    ctx.Audio.PlaySfx(SfxId.Jump, 0.9f);
                    ctx.Particles.SpawnPopup(new Vector2(580, 440), "BIG AIR!", Palette.MarqueeAmber, 1.2f);
                    h.Z = 150f + (float)_rng.NextDouble() * 80f;
                }
                else if (_turbo <= 0f)
                {
                    _speed = MathF.Max(26f, _speed * 0.56f);
                    ctx.CameraFx.AddTrauma(0.55f);
                    ctx.Audio.PlaySfx(SfxId.HitHeavy);
                    h.Z = 150f + (float)_rng.NextDouble() * 80f;
                }
            }
            if (h.Z < -12f)
            {
                h.Z = 150f + (float)_rng.NextDouble() * 75f;
                h.X = -4.2f + _rng.Next(0, 3) * 4.2f;
            }
        }

        _cam.FovY = Physics2D.MoveToward(_cam.FovY, _turbo > 0f ? 72f : 58f + _speed * 0.12f, dt * 36f);
        _cam.Position = new Vector3(_carX * 0.72f, 3.65f + _carY * 0.45f, -7.4f);
        _cam.Target = new Vector3(_carX * 0.45f + curve * 1.9f, 1.35f, 18f);

        if (_dist >= _theme.GoalDistance)
        {
            ctx.AddScore((int)(_timeLeft * 130f), new Vector2(640, 290));
            ctx.TriggerVictory();
        }
        else if (_timeLeft <= 0f) ctx.TriggerGameOver();
    }

    public void Render(GameContext ctx)
    {
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 330, _theme.SkyTop, _theme.SkyHorizon);
        Raylib.BeginMode3D(_cam);

        Raylib.DrawPlane(new Vector3(0, -0.05f, 80f), new Vector2(240f, 250f), _theme.TerrainColor);
        float curveBase = MathF.Sin(_dist * 0.011f);
        float zOff = _dist % 8f;

        for (int s = -2; s < 26; s++)
        {
            float z = s * 8f - zOff;
            float d = MathF.Max(0f, z);
            float cx = curveBase * d * d * 0.0016f;
            bool alt = (((int)(_dist / 8f) + s) & 1) == 0;

            Raylib.DrawCube(new Vector3(cx, 0f, z), 12.6f, 0.08f, 8.2f, alt ? _theme.TrackColor : Palette.Lerp(_theme.TrackColor, _theme.TerrainColor, 0.25f));
            Raylib.DrawCube(new Vector3(cx - 6.6f, 0.16f, z), 0.7f, 0.32f, 8.2f, alt ? Palette.MarqueeAmber : Palette.WarmIvory);
            Raylib.DrawCube(new Vector3(cx + 6.6f, 0.16f, z), 0.7f, 0.32f, 8.2f, alt ? Palette.MarqueeAmber : Palette.WarmIvory);

            if (s % 3 == 0 && z > -4f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pp = new(cx + side * 10.2f, 0f, z);
                    Raylib.DrawCylinder(pp, 0.35f, 0.55f, 3.8f, 8, _theme.PropTrunk);
                    Raylib.DrawCylinder(pp + new Vector3(0, 3.6f, 0), 0.1f, 2.2f, 3.4f, 8, _theme.PropTop);
                }
            }
        }

        // Jump ramps & Trail boulders
        for (int i = 0; i < _hazards.Length; i++)
        {
            ref readonly HazardBoulder h = ref _hazards[i];
            if (h.Z < -8f || h.Z > 175f) continue;
            float cx = curveBase * MathF.Max(0f, h.Z) * MathF.Max(0f, h.Z) * 0.0016f;
            Vector3 hp = new(cx + h.X, 0.3f, h.Z);
            if (h.IsJumpRamp)
                Raylib.DrawCube(hp, 3.2f, 0.5f, 3.6f, Palette.MarqueeAmber);
            else
                Raylib.DrawSphere(hp + new Vector3(0, 0.4f, 0), 0.85f, _theme.PropTrunk);
        }

        // Player Blender 3D Rally 4x4!
        Vector3 carPos = new(_carX, 0.06f + _carY, 0f);
        if (ctx.Assets.TryGetModel("rally_4x4", out Model rally))
            Raylib.DrawModelEx(rally, carPos, Vector3.UnitY, -_tilt, Vector3.One * 1.0f, _theme.CarTint);
        else
            Raylib.DrawCube(carPos + Vector3.UnitY, 2f, 1.3f, 4f, Palette.SunsetCoral);

        Raylib.EndMode3D();

        int kmh = (int)(_speed * 2.65f);
        Rectangle spdBox = new(GameContext.Width - 210, GameContext.Height - 118, 190, 82);
        DrawHelpers.DrawPanel(spdBox, Palette.WithAlpha(Palette.CabinetIndigo, 220), Palette.MarqueeAmber, 0.14f, 1.8f);
        Raylib.DrawTextEx(ctx.Assets.MonoFont, $"{kmh:D3}", new Vector2(spdBox.X + 18, spdBox.Y + 12), 42, 1f, Palette.WarmIvory);
        Raylib.DrawTextEx(ctx.Assets.BodyBoldFont, "4x4", new Vector2(spdBox.X + 132, spdBox.Y + 34), 18, 1f, Palette.PhosphorMint);
        DrawHelpers.DrawProgressBar(new Rectangle(spdBox.X + 14, spdBox.Y + 62, 162, 10), Math.Clamp(_dist / _theme.GoalDistance, 0f, 1f), Palette.MarqueeAmber, Palette.CabinetVoid, Palette.HairlineBorder);
        DrawHelpers.DrawCenteredText(ctx.Assets.MonoFont, $"STAGE TIME {MathF.Max(0f, _timeLeft):00.0}s", 640, 64, 24, 1f, _timeLeft < 10f ? Palette.CandyRed : Palette.MarqueeAmber);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx)
    {
        int pct = (int)Math.Clamp(_dist / _theme.GoalDistance * 100f, 0f, 100f);
        return Localization.Pick($"Rally Stage {ctx.Wave}/3 · {pct}%", $"Etape Reli {ctx.Wave}/3 · {pct}%");
    }
}
