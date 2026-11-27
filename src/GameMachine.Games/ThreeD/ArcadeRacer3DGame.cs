using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.ThreeD;

public sealed record Racer3DTheme(
    string ModelKey,
    string RivalModelKey,
    Color SkyTop,
    Color SkyHorizon,
    Color RoadColor,
    Color ShoulderA,
    Color ShoulderB,
    Color GroundColor,
    bool IsCoastalSunset,
    float GoalDistance);

/// <summary>
/// TRUE 3D Arcade Racing Engine powering Sunset Horizon 3D (supercar_retro.glb) &amp;
/// Apex Velocity 3D (gt_racer.glb) with dynamic curved 3D road, drift sparks, Nitro Overdrive,
/// checkpoint timer / 3-lap championship, and AI rival traffic.
/// </summary>
public sealed class ArcadeRacer3DGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly Racer3DTheme _theme;

    private struct TrafficCar { public float LaneX, Z, Speed; public Color Tint; public bool Active; }

    private readonly TrafficCar[] _rivals = new TrafficCar[8];
    private float _playerX, _speed, _distance, _steerTilt, _nitroTimer, _timeLeft;
    private Camera3D _cam;
    private readonly Random _rng = new(1202);

    public ArcadeRacer3DGame(GameDescriptor descriptor, Racer3DTheme theme)
    {
        Descriptor = descriptor;
        _theme = theme;
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3);
        _playerX = 0f;
        _speed = 46f;
        _distance = 0f;
        _steerTilt = 0f;
        _nitroTimer = 0f;
        _timeLeft = 55f;

        for (int i = 0; i < _rivals.Length; i++)
        {
            _rivals[i] = new TrafficCar
            {
                LaneX = -4.2f + (i % 3) * 4.2f,
                Z = 45f + i * 38f,
                Speed = 24f + (i % 4) * 5.5f,
                Tint = (i & 1) == 0 ? Palette.ElectricCobalt : Palette.MarqueeAmber,
                Active = true
            };
        }

        _cam = new Camera3D
        {
            Position = new Vector3(0f, 3.6f, -7.8f),
            Target = new Vector3(0f, 1.1f, 14f),
            Up = Vector3.UnitY,
            FovY = 58f,
            Projection = CameraProjection.Perspective
        };
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _timeLeft -= dt;
        if (_nitroTimer > 0f) _nitroTimer -= dt;

        // Turbo Dash / Nitro Overdrive Ultimate
        if (inp.DashPressed && ctx.TryTriggerDash(0.45f, 1.5f))
        {
            _speed = MathF.Min(115f, _speed + 24f);
            ctx.Particles.SpawnShockwave(new Vector2(640, 560), Palette.ElectricCobalt, 120f, 0.3f, 4f);
        }
        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _nitroTimer = 4.2f;
            _speed = 128f;
            ctx.Particles.SpawnExplosion(new Vector2(640, 560), Palette.MarqueeAmber, Palette.ElectricCobalt, 32, 280f, 180f);
        }

        bool braking = inp.Move.Y > 0.35f || inp.AltHeld;
        float maxSpd = _nitroTimer > 0f ? 128f : (ctx.DashTimer > 0f ? 108f : 86f);
        float accel = braking ? -65f : 32f;
        _speed = Math.Clamp(_speed + accel * dt, 22f, maxSpd);

        // Gentle sweeping road curve drift
        float curve = MathF.Sin(_distance * 0.0085f) * 2.2f;
        float steer = inp.Move.X;
        _playerX = Math.Clamp(_playerX + (steer * 12.5f - curve * (_speed / 95f) * 2.4f) * dt, -5.6f, 5.6f);
        _steerTilt = Physics2D.MoveToward(_steerTilt, steer * 15f, dt * 65f);

        // Off-road drag
        if (MathF.Abs(_playerX) > 4.9f) _speed = MathF.Max(28f, _speed - 36f * dt);

        // Drift sparks on sharp steering
        if (MathF.Abs(steer) > 0.55f && _speed > 55f)
            ctx.Particles.Emit(new Vector2(640 + _playerX * 32f, 565f), new Vector2(-steer * 140f, -60f),
                Palette.MarqueeAmber, Palette.CandyRed, 0.25f, 4f, 0.94f, 180f, ParticleShape.Spark);

        _distance += _speed * dt;
        ctx.Score = Math.Max(ctx.Score, (int)(_distance * 2.4f));
        ctx.Wave = Math.Min(3, 1 + (int)(_distance / (_theme.GoalDistance / 3f)));
        ctx.UltimateCharge = MathF.Min(100f, ctx.UltimateCharge + dt * (_speed * 0.09f));

        // Update AI Traffic / Rival Racers
        for (int i = 0; i < _rivals.Length; i++)
        {
            ref TrafficCar c = ref _rivals[i];
            c.Z -= (_speed - c.Speed) * dt;

            // Near-miss overtake combo bonus!
            if (c.Z < 2.2f && c.Z > -2.5f && MathF.Abs(c.LaneX - _playerX) < 1.85f)
            {
                if (_nitroTimer <= 0f && ctx.DashTimer <= 0f)
                {
                    _speed = MathF.Max(26f, _speed * 0.52f);
                    c.Z = 140f + (float)_rng.NextDouble() * 80f;
                    ctx.CameraFx.AddTrauma(0.65f);
                    ctx.Audio.PlaySfx(SfxId.HitHeavy);
                    ctx.Particles.SpawnExplosion(new Vector2(640, 500), Palette.CandyRed, Palette.MarqueeAmber, 22, 240f, 80f);
                }
                else
                {
                    // Nitro smash through!
                    c.Z = 150f + (float)_rng.NextDouble() * 80f;
                    ctx.AddScore(450, new Vector2(640, 440));
                    ctx.Audio.PlaySfx(SfxId.Explosion, 1.1f);
                }
            }
            else if (c.Z < -12f)
            {
                // Clean pass!
                ctx.AddScore(140, new Vector2(640, 480));
                c.Z = 140f + (float)_rng.NextDouble() * 90f;
                c.LaneX = -4.0f + _rng.Next(0, 3) * 4.0f;
            }
        }

        // Dynamic Chase Cam FOV boost
        _cam.FovY = Physics2D.MoveToward(_cam.FovY, _nitroTimer > 0f ? 74f : (56f + _speed * 0.14f), dt * 40f);
        _cam.Position = new Vector3(_playerX * 0.72f, 3.45f, -7.2f);
        _cam.Target = new Vector3(_playerX * 0.45f + curve * 1.8f, 1.25f, 18f);

        if (_distance >= _theme.GoalDistance)
        {
            ctx.AddScore((int)(_timeLeft * 120f), new Vector2(640, 300));
            ctx.TriggerVictory();
        }
        else if (_timeLeft <= 0f)
        {
            ctx.TriggerGameOver();
        }
    }

    public void Render(GameContext ctx)
    {
        // Vibrant Horizon Sky
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 330, _theme.SkyTop, _theme.SkyHorizon);
        if (_theme.IsCoastalSunset)
        {
            // Retro glowing golden-coral sun over ocean horizon
            Raylib.DrawCircle(640, 295, 92, Palette.MarqueeAmber);
            for (int sl = 0; sl < 5; sl++)
                Raylib.DrawRectangle(530, 312 + sl * 15, 220, 4 + sl, _theme.SkyHorizon);
        }

        Raylib.BeginMode3D(_cam);

        // Ground plain
        Raylib.DrawPlane(new Vector3(0, -0.05f, 80f), new Vector2(220f, 240f), _theme.GroundColor);

        // Curved 3D Road Strips + Rumble Curbs + Roadside Scenery
        float curveBase = MathF.Sin(_distance * 0.0085f);
        float zOff = _distance % 8f;
        for (int s = -2; s < 26; s++)
        {
            float z = s * 8f - zOff;
            float depth = MathF.Max(0f, z);
            float cx = curveBase * depth * depth * 0.0014f;
            bool alt = (((int)(_distance / 8f) + s) & 1) == 0;

            // Asphalt ribbon
            Raylib.DrawCube(new Vector3(cx, 0f, z), 12.2f, 0.08f, 8.2f, alt ? _theme.RoadColor : Palette.CabinetIndigo);
            // Rumble curbs
            Color curb = alt ? _theme.ShoulderA : _theme.ShoulderB;
            Raylib.DrawCube(new Vector3(cx - 6.5f, 0.06f, z), 0.9f, 0.14f, 8.2f, curb);
            Raylib.DrawCube(new Vector3(cx + 6.5f, 0.06f, z), 0.9f, 0.14f, 8.2f, curb);
            // Center lane dashes
            if (alt)
            {
                Raylib.DrawCube(new Vector3(cx - 2.0f, 0.06f, z), 0.18f, 0.04f, 4.0f, Palette.MarqueeAmber);
                Raylib.DrawCube(new Vector3(cx + 2.0f, 0.06f, z), 0.18f, 0.04f, 4.0f, Palette.MarqueeAmber);
            }

            // Palms (Coastal) or Illuminated Stadium Gantries (GT Circuit)
            if (s % 3 == 0 && z > -4f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 propPos = new(cx + side * 9.5f, 0f, z);
                    if (_theme.IsCoastalSunset)
                    {
                        Raylib.DrawCylinder(propPos, 0.22f, 0.34f, 5.2f, 8, Palette.AmberDeep);
                        Raylib.DrawSphere(propPos + new Vector3(0, 5.4f, 0), 1.45f, Palette.PhosphorMint);
                    }
                    else
                    {
                        Raylib.DrawCube(propPos + new Vector3(0, 2.8f, 0), 0.45f, 5.6f, 0.45f, Palette.AnodizedSteel);
                        Raylib.DrawCube(propPos + new Vector3(0, 5.5f, 0), 1.4f, 0.35f, 0.4f, Palette.ElectricCobalt);
                    }
                }
            }
        }

        // Render Rival Cars using Blender 3D Models!
        bool hasRivalModel = ctx.Assets.TryGetModel(_theme.RivalModelKey, out Model rivalModel);
        for (int i = 0; i < _rivals.Length; i++)
        {
            ref readonly TrafficCar c = ref _rivals[i];
            if (c.Z < -8f || c.Z > 180f) continue;
            float cx = curveBase * MathF.Max(0f, c.Z) * MathF.Max(0f, c.Z) * 0.0014f;
            Vector3 rp = new(cx + c.LaneX, 0.05f, c.Z);
            if (hasRivalModel)
                Raylib.DrawModelEx(rivalModel, rp, Vector3.UnitY, 0f, Vector3.One * 0.92f, c.Tint);
            else
                Raylib.DrawCube(rp + Vector3.UnitY, 2f, 1.1f, 4f, c.Tint);
        }

        // Render Player Supercar / GT Racer (Blender MCP GLB!)
        Vector3 playerPos = new(_playerX, 0.06f, 0f);
        if (ctx.Assets.TryGetModel(_theme.ModelKey, out Model carModel))
            Raylib.DrawModelEx(carModel, playerPos, Vector3.UnitY, -_steerTilt, Vector3.One * 1.0f, Color.White);
        else
            Raylib.DrawCube(playerPos + Vector3.UnitY, 2f, 1f, 4.2f, Palette.CandyRed);

        if (_nitroTimer > 0f)
            Raylib.DrawSphere(playerPos + new Vector3(0, 0.45f, -2.35f), 0.55f, Palette.WithAlpha(Palette.ElectricCobalt, 200));

        Raylib.EndMode3D();

        // Crisp Digital Arcade Speedometer & Progress Bar
        int kmh = (int)(_speed * 2.85f);
        Rectangle spdBox = new(GameContext.Width - 210, GameContext.Height - 118, 190, 82);
        DrawHelpers.DrawPanel(spdBox, Palette.WithAlpha(Palette.CabinetIndigo, 220), _nitroTimer > 0f ? Palette.PhosphorMint : Palette.MarqueeAmber, 0.14f, 1.8f);
        Raylib.DrawTextEx(ctx.Assets.MonoFont, $"{kmh:D3}", new Vector2(spdBox.X + 18, spdBox.Y + 12), 42, 1f, _nitroTimer > 0f ? Palette.PhosphorMint : Palette.WarmIvory);
        Raylib.DrawTextEx(ctx.Assets.BodyBoldFont, "KM/H", new Vector2(spdBox.X + 128, spdBox.Y + 34), 16, 1f, Palette.MarqueeAmber);
        DrawHelpers.DrawProgressBar(new Rectangle(spdBox.X + 14, spdBox.Y + 62, 162, 10), Math.Clamp(_distance / _theme.GoalDistance, 0f, 1f), Palette.PhosphorMint, Palette.CabinetVoid, Palette.HairlineBorder);

        // Timer center badge
        DrawHelpers.DrawCenteredText(ctx.Assets.MonoFont, $"TIME {MathF.Max(0f, _timeLeft):00.0}s", 640, 64, 24, 1f, _timeLeft < 10f ? Palette.CandyRed : Palette.MarqueeAmber);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx)
    {
        int pct = (int)Math.Clamp(_distance / _theme.GoalDistance * 100f, 0f, 100f);
        return Localization.Pick($"Lap {ctx.Wave}/3 · {pct}% Complete", $"Putaran {ctx.Wave}/3 · {pct}% Selesai");
    }
}
