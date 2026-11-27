using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.ThreeD;

public sealed record SkyStrikerTheme(Color SkyTop, Color SkyBot, Color TrenchCol, Color ArchCol, Color JetTint, Color EnemyTint, float SpeedScale = 1f);

/// <summary>
/// TRUE 3D Rail Flight Combat Engine (After Burner / Space Harrier / Starblade 3D Reborn)
/// starring the Blender MCP starfighter_3d.glb &amp; mech_drone.glb inside sweeping 3D neon canyons!
/// </summary>
public sealed class SkyStriker3DGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly SkyStrikerTheme _theme;

    private struct AirBandit { public Vector3 Pos; public float Phase; public int Hp; public bool Active; }
    private struct Laser3D { public Vector3 Pos; public bool Active; }

    private readonly AirBandit[] _bandits = new AirBandit[12];
    private readonly Laser3D[] _lasers = new Laser3D[32];
    private Vector3 _jetPos;
    private float _roll, _fireCd, _spawnCd, _flightZ, _invuln;
    private int _kills;
    private Camera3D _cam;
    private readonly Random _rng = new(2020);

    public SkyStriker3DGame(GameDescriptor desc, SkyStrikerTheme theme) { Descriptor = desc; _theme = theme; }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 4);
        Array.Clear(_bandits);
        Array.Clear(_lasers);
        _jetPos = new Vector3(0, 2.2f, 0);
        _roll = 0f; _flightZ = 0f; _kills = 0; _invuln = 1.2f; _spawnCd = 0.5f;
        _cam = new Camera3D
        {
            Position = new Vector3(0, 4.2f, -8.5f),
            Target = new Vector3(0, 2.2f, 18f),
            Up = Vector3.UnitY,
            FovY = 58f,
            Projection = CameraProjection.Perspective
        };
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _flightZ += 48f * _theme.SpeedScale * dt;
        if (_fireCd > 0f) _fireCd -= dt;
        if (_invuln > 0f) _invuln -= dt;

        // Barrel Roll Dash
        if (inp.DashPressed && ctx.TryTriggerDash(0.35f, 1.0f))
            ctx.Particles.SpawnShockwave(new Vector2(640, 420), Palette.ElectricCobalt, 95f, 0.28f, 4f);

        float spd = ctx.DashTimer > 0f ? 14.5f : 8.5f;
        _jetPos.X = Math.Clamp(_jetPos.X + inp.Move.X * spd * dt, -5.8f, 5.8f);
        _jetPos.Y = Math.Clamp(_jetPos.Y - inp.Move.Y * spd * 0.72f * dt, 0.8f, 5.2f);
        _roll = ctx.DashTimer > 0f ? _roll + 1080f * dt : Physics2D.MoveToward(_roll, -inp.Move.X * 26f, dt * 110f);

        if ((inp.FireHeld || inp.FirePressed) && _fireCd <= 0f)
        {
            _fireCd = 0.11f;
            SpawnLaser(_jetPos + new Vector3(-1.1f, 0, 1.5f));
            SpawnLaser(_jetPos + new Vector3(1.1f, 0, 1.5f));
            ctx.Audio.PlaySfx(SfxId.Laser, 1.2f, 0.45f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Lock-On Homing Salvo destroys every bandit in airspace!
            for (int i = 0; i < _bandits.Length; i++)
            {
                if (!_bandits[i].Active) continue;
                Vector2 sc = Raylib.GetWorldToScreen(_bandits[i].Pos, _cam);
                _bandits[i].Active = false;
                _kills++;
                ctx.AddScore(350, sc);
                ctx.Particles.SpawnExplosion(sc, Palette.MarqueeAmber, Palette.ElectricCobalt, 24, 260f, 90f);
            }
        }

        _spawnCd -= dt;
        if (_spawnCd <= 0f)
        {
            _spawnCd = MathF.Max(0.45f, 1.15f / _theme.SpeedScale);
            for (int i = 0; i < _bandits.Length; i++)
            {
                if (_bandits[i].Active) continue;
                _bandits[i] = new AirBandit
                {
                    Pos = new Vector3((float)(_rng.NextDouble() * 10 - 5), 1.2f + (float)_rng.NextDouble() * 3.6f, 68f),
                    Phase = i * 1.3f,
                    Hp = 2,
                    Active = true
                };
                break;
            }
        }

        // Update lasers
        for (int i = 0; i < _lasers.Length; i++)
        {
            ref Laser3D l = ref _lasers[i];
            if (!l.Active) continue;
            l.Pos.Z += 120f * dt;
            if (l.Pos.Z > 75f) { l.Active = false; continue; }

            for (int b = 0; b < _bandits.Length; b++)
            {
                if (!_bandits[b].Active) continue;
                if (Vector3.Distance(l.Pos, _bandits[b].Pos) < 2.2f)
                {
                    l.Active = false;
                    _bandits[b].Hp--;
                    Vector2 sc = Raylib.GetWorldToScreen(_bandits[b].Pos, _cam);
                    ctx.Particles.SpawnHitSparks(sc, Palette.MarqueeAmber, 10, 200f);
                    if (_bandits[b].Hp <= 0)
                    {
                        _bandits[b].Active = false;
                        _kills++;
                        ctx.AddScore(260, sc);
                        ctx.Audio.PlaySfx(SfxId.Explosion, 1.1f, 0.55f);
                        ctx.Particles.SpawnExplosion(sc, Palette.CandyRed, Palette.MarqueeAmber, 22, 240f, 70f);
                    }
                    break;
                }
            }
        }

        // Update bandits
        for (int i = 0; i < _bandits.Length; i++)
        {
            ref AirBandit b = ref _bandits[i];
            if (!b.Active) continue;
            b.Phase += dt * 2.5f;
            b.Pos.Z -= 26f * _theme.SpeedScale * dt;
            b.Pos.X += MathF.Sin(b.Phase) * 2.4f * dt;
            if (b.Pos.Z < -6f) { b.Active = false; continue; }

            if (_invuln <= 0f && ctx.DashTimer <= 0f && Vector3.Distance(_jetPos, b.Pos) < 2.1f)
            {
                b.Active = false;
                ctx.RegisterPlayerDamage(new Vector2(640, 420));
                _invuln = 1.5f;
            }
        }

        _cam.Position = Vector3.Lerp(_cam.Position, new Vector3(_jetPos.X * 0.55f, _jetPos.Y + 1.8f, -8.2f), dt * 7f);
        _cam.Target = new Vector3(_jetPos.X * 0.4f, _jetPos.Y + 0.3f, 22f);

        ctx.Wave = Math.Min(3, 1 + _kills / 8);
        if (_kills >= 24) ctx.TriggerVictory();
    }

    private void SpawnLaser(Vector3 pos)
    {
        for (int i = 0; i < _lasers.Length; i++)
            if (!_lasers[i].Active) { _lasers[i] = new Laser3D { Pos = pos, Active = true }; return; }
    }

    public void Render(GameContext ctx)
    {
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 350, _theme.SkyTop, _theme.SkyBot);
        Raylib.BeginMode3D(_cam);

        // Sweeping 3D Neon Canyon Floor & Overhead Trench Arches
        Raylib.DrawPlane(new Vector3(0, 0, 35f), new Vector2(36f, 120f), _theme.TrenchCol);
        float zOff = _flightZ % 12f;
        for (int k = 0; k < 8; k++)
        {
            float z = k * 12f - zOff;
            Raylib.DrawCube(new Vector3(-9.5f, 4.2f, z), 2.2f, 8.4f, 2.2f, _theme.TrenchCol);
            Raylib.DrawCube(new Vector3(9.5f, 4.2f, z), 2.2f, 8.4f, 2.2f, _theme.TrenchCol);
            Raylib.DrawCube(new Vector3(0f, 8.6f, z), 21.0f, 0.55f, 0.7f, _theme.ArchCol);
        }

        // Lasers
        for (int i = 0; i < _lasers.Length; i++)
            if (_lasers[i].Active)
                Raylib.DrawCube(_lasers[i].Pos, 0.22f, 0.22f, 3.2f, Palette.PhosphorMint);

        // Enemy 3D Squadrons (Blender mech_drone.glb)
        bool hasEnemy = ctx.Assets.TryGetModel("mech_drone", out Model enemyModel);
        for (int i = 0; i < _bandits.Length; i++)
        {
            if (!_bandits[i].Active) continue;
            if (hasEnemy) Raylib.DrawModelEx(enemyModel, _bandits[i].Pos, Vector3.UnitY, 0f, Vector3.One * 1.15f, _theme.EnemyTint);
            else Raylib.DrawCube(_bandits[i].Pos, 1.5f, 1.2f, 1.5f, _theme.EnemyTint);
        }

        // Player Blender 3D Starfighter (starfighter_3d.glb)!
        if (ctx.Assets.TryGetModel("starfighter_3d", out Model jet))
            Raylib.DrawModelEx(jet, _jetPos, Vector3.UnitZ, _roll, Vector3.One * 0.95f, _theme.JetTint);
        else
            Raylib.DrawCube(_jetPos, 2.4f, 0.6f, 3.2f, Palette.ElectricCobalt);

        Raylib.EndMode3D();

        // Forward targeting HUD projection
        Vector2 reticle = Raylib.GetWorldToScreen(_jetPos + new Vector3(0, 0.4f, 24f), _cam);
        Raylib.DrawCircleLines((int)reticle.X, (int)reticle.Y, 26f, Palette.PhosphorMint);
        Raylib.DrawCircleLines((int)reticle.X, (int)reticle.Y, 8f, Palette.MarqueeAmber);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Air Targets Destroyed: {_kills}/24", $"Target Udara Hancur: {_kills}/24");
}
