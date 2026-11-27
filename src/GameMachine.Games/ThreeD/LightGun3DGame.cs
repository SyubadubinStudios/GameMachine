using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.ThreeD;

public sealed record LightGun3DTheme(
    string BossName,
    Color CorridorColor,
    Color AccentColor,
    Color EnemyTint,
    Color BossTint);

/// <summary>
/// TRUE 3D Cover-and-Reload Rail Shooter powering Crisis Protocol 3D &amp; Crypt Vanguard 3D!
/// Uses Blender MCP rigged mech_drone.glb models projected accurately to the mouse/gamepad crosshair,
/// tactical cover + instant reload (Right-Click / Shift), critical weakpoints, and Time-Freeze Ultimate.
/// </summary>
public sealed class LightGun3DGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly LightGun3DTheme _theme;

    private struct Target3D
    {
        public Vector3 Pos;
        public float BaseX, Phase, AttackTimer, Scale;
        public int Hp, MaxHp;
        public bool IsBoss, Active;
    }

    private readonly Target3D[] _targets = new Target3D[10];
    private Camera3D _cam;
    private int _ammo = 8;
    private const int MaxAmmo = 8;
    private bool _inCover;
    private float _freezeTimer, _muzzleFlash, _railProgress;
    private readonly Random _rng = new(1303);

    public LightGun3DGame(GameDescriptor descriptor, LightGun3DTheme theme)
    {
        Descriptor = descriptor;
        _theme = theme;
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 5);
        _ammo = MaxAmmo;
        _inCover = false;
        _freezeTimer = 0f;
        _railProgress = 0f;
        _cam = new Camera3D
        {
            Position = new Vector3(0f, 1.8f, 9.2f),
            Target = new Vector3(0f, 1.5f, 0f),
            Up = Vector3.UnitY,
            FovY = 50f,
            Projection = CameraProjection.Perspective
        };
        SpawnWave(ctx, 1);
    }

    private void SpawnWave(GameContext ctx, int wave)
    {
        Array.Clear(_targets);
        ctx.IsBossActive = wave >= 3;
        int count = wave >= 3 ? 4 : 4 + wave;
        for (int i = 0; i < count; i++)
        {
            bool boss = wave >= 3 && i == 0;
            float bx = boss ? 0f : -4.4f + (i % 4) * 2.9f;
            float bz = boss ? -1.5f : -2.5f + (i % 3) * 2.2f;
            _targets[i] = new Target3D
            {
                Pos = new Vector3(bx, boss ? 1.4f : 1.0f + (i % 2) * 0.9f, bz),
                BaseX = bx,
                Phase = i * 1.4f,
                AttackTimer = boss ? 2.6f : 3.2f + i * 0.6f,
                Scale = boss ? 1.75f : 0.92f,
                Hp = boss ? 18 : 2 + wave / 2,
                MaxHp = boss ? 18 : 2 + wave / 2,
                IsBoss = boss,
                Active = true
            };
        }
        if (ctx.IsBossActive) ctx.Audio.PlaySfx(SfxId.BossWarning);
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        _railProgress += dt;
        if (_muzzleFlash > 0f) _muzzleFlash -= dt;
        if (_freezeTimer > 0f) _freezeTimer -= dt;

        // Tactical Cover & Instant Reload (Right-Click / Alt / Dash)
        bool wantCover = inp.AltHeld || ctx.Input.MouseRightHeld;
        if (wantCover && !_inCover)
        {
            _ammo = MaxAmmo;
            ctx.Audio.PlaySfx(SfxId.Reload);
        }
        _inCover = wantCover;

        if (inp.DashPressed && ctx.TryTriggerDash(0.25f, 0.9f))
        {
            _ammo = MaxAmmo;
            ctx.Audio.PlaySfx(SfxId.Reload, 1.15f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            _freezeTimer = 5.0f;
            _ammo = MaxAmmo;
            ctx.Particles.SpawnShockwave(ctx.Input.MousePos, Palette.ElectricCobalt, 260f, 0.45f, 6f);
        }

        // Smooth camera cover duck + subtle rail sway
        float camY = _inCover ? 0.55f : 1.85f;
        _cam.Position = Vector3.Lerp(_cam.Position, new Vector3(MathF.Sin(_railProgress * 0.6f) * 0.6f, camY, 9.2f), dt * 10f);
        _cam.Target = new Vector3((ctx.Input.MousePos.X / GameContext.Width - 0.5f) * 2.0f, _inCover ? 0.8f : 1.55f, 0f);

        // Fire light gun shot at crosshair!
        if (!_inCover && (inp.FirePressed || ctx.Input.MouseLeftPressed))
        {
            if (_ammo > 0)
            {
                _ammo--;
                _muzzleFlash = 0.08f;
                ctx.Audio.PlaySfx(SfxId.HeavyShot, 1.15f, 0.65f);
                ctx.CameraFx.AddTrauma(0.18f);
                EvaluateShot(ctx, ctx.Input.MousePos);
            }
            else
            {
                ctx.Audio.PlaySfx(SfxId.UiBack, 1.4f, 0.5f);
                ctx.Particles.SpawnPopup(ctx.Input.MousePos, "RELOAD [RMB]", Palette.CandyRed, 1.0f);
            }
        }

        // Update 3D enemy drones
        int alive = 0;
        float enemyDt = _freezeTimer > 0f ? dt * 0.20f : dt;
        for (int i = 0; i < _targets.Length; i++)
        {
            ref Target3D t = ref _targets[i];
            if (!t.Active) continue;
            alive++;

            t.Phase += enemyDt * (t.IsBoss ? 1.4f : 2.1f);
            t.Pos.X = t.BaseX + MathF.Sin(t.Phase) * (t.IsBoss ? 2.4f : 1.25f);
            t.Pos.Y = (t.IsBoss ? 1.35f : 1.1f) + MathF.Cos(t.Phase * 1.3f) * 0.35f;

            t.AttackTimer -= enemyDt;
            if (t.AttackTimer <= 0f)
            {
                t.AttackTimer = t.IsBoss ? 2.1f : 2.9f + (float)_rng.NextDouble() * 1.4f;
                if (!_inCover && ctx.DashTimer <= 0f)
                {
                    ctx.RegisterPlayerDamage(new Vector2(640, 360));
                }
                else
                {
                    ctx.Particles.SpawnPopup(new Vector2(640, 520), "COVER BLOCKED!", Palette.PhosphorMint, 1.0f);
                }
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1400, new Vector2(640, 280));
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else SpawnWave(ctx, ctx.Wave);
        }
    }

    private void EvaluateShot(GameContext ctx, Vector2 aim)
    {
        for (int i = 0; i < _targets.Length; i++)
        {
            ref Target3D t = ref _targets[i];
            if (!t.Active) continue;
            Vector2 center = Raylib.GetWorldToScreen(t.Pos + new Vector3(0, 1.2f * t.Scale, 0), _cam);
            float hitR = 64f * t.Scale;
            float dist = Vector2.Distance(aim, center);
            if (dist <= hitR)
            {
                bool crit = dist <= hitR * 0.42f;
                t.Hp -= crit ? 2 : 1;
                ctx.Particles.SpawnHitSparks(aim, crit ? Palette.MarqueeAmber : Palette.PhosphorMint, crit ? 18 : 10, 240f);
                ctx.AddScore(crit ? 260 : 120, aim - new Vector2(0, 22));
                if (crit) ctx.Particles.SpawnPopup(aim - new Vector2(36, 46), "CRITICAL!", Palette.MarqueeAmber, 1.1f);

                if (t.Hp <= 0)
                {
                    t.Active = false;
                    ctx.AddScore(t.IsBoss ? 2500 : 400, center);
                    ctx.Audio.PlaySfx(SfxId.Explosion, t.IsBoss ? 0.7f : 1.15f);
                    ctx.Particles.SpawnExplosion(center, _theme.AccentColor, Palette.MarqueeAmber, t.IsBoss ? 48 : 24, 280f, t.IsBoss ? 140f : 75f);
                }
                return;
            }
        }
    }

    public void Render(GameContext ctx)
    {
        Raylib.ClearBackground(Palette.CabinetVoid);
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 350, _theme.CorridorColor, Palette.CabinetVoid);

        Raylib.BeginMode3D(_cam);

        // 3D Tactical Corridor / Gothic Vault Ribs
        Raylib.DrawPlane(new Vector3(0, 0, 0), new Vector2(22f, 30f), Palette.AnodizedSteel);
        for (int z = -10; z <= 8; z += 4)
        {
            Raylib.DrawCube(new Vector3(-7.2f, 2.8f, z), 0.6f, 5.6f, 0.6f, _theme.CorridorColor);
            Raylib.DrawCube(new Vector3(7.2f, 2.8f, z), 0.6f, 5.6f, 0.6f, _theme.CorridorColor);
            Raylib.DrawCube(new Vector3(0f, 5.6f, z), 15.0f, 0.4f, 0.4f, _theme.AccentColor);
        }

        // Low Cover Barricade right in front of camera
        Raylib.DrawCube(new Vector3(0f, 0.55f, 6.2f), 5.2f, 1.1f, 0.45f, Palette.CabinetIndigo);
        Raylib.DrawCubeWires(new Vector3(0f, 0.55f, 6.2f), 5.22f, 1.12f, 0.47f, _theme.AccentColor);

        // Render Blender MCP Rigged Mech Drones & Boss!
        bool hasMech = ctx.Assets.TryGetModel("mech_drone", out Model mech);
        for (int i = 0; i < _targets.Length; i++)
        {
            ref readonly Target3D t = ref _targets[i];
            if (!t.Active) continue;
            Color tint = t.AttackTimer < 0.75f ? Palette.CandyRed : (t.IsBoss ? _theme.BossTint : _theme.EnemyTint);
            if (hasMech)
                Raylib.DrawModelEx(mech, t.Pos, Vector3.UnitY, 0f, Vector3.One * t.Scale, tint);
            else
                Raylib.DrawCube(t.Pos + Vector3.UnitY, 1.2f * t.Scale, 1.4f * t.Scale, 1.0f * t.Scale, tint);

            // Warning lock ring when enemy is about to fire!
            if (t.AttackTimer < 0.85f)
                Raylib.DrawSphereWires(t.Pos + new Vector3(0, 1.25f * t.Scale, 0), 0.9f * t.Scale, 8, 8, Palette.CandyRed);
        }

        Raylib.EndMode3D();

        // Screen-space Enemy Threat Warning + Boss HP Bar
        for (int i = 0; i < _targets.Length; i++)
        {
            if (!_targets[i].Active) continue;
            Vector2 sc = Raylib.GetWorldToScreen(_targets[i].Pos + new Vector3(0, 1.9f * _targets[i].Scale, 0), _cam);
            if (_targets[i].AttackTimer < 0.85f)
                DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, "ACTION! [RMB COVER]", sc.X, sc.Y - 24, 20, 1f, Palette.CandyRed);
            if (_targets[i].IsBoss)
            {
                DrawHelpers.DrawProgressBar(new Rectangle(390, 66, 500, 16), _targets[i].Hp / (float)_targets[i].MaxHp, Palette.CandyRed, Palette.AnodizedSteel, Palette.MarqueeAmber);
                DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, _theme.BossName, 640, 84, 20, 1.5f, Palette.MarqueeAmber);
            }
        }

        // Cover tint + Ammo Magazine Display
        if (_inCover)
            DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, Localization.Pick("IN COVER · RELOADED", "BERLINDUNG · AMUNISI PENUH"), 640, 560, 32, 2f, Palette.PhosphorMint);

        for (int a = 0; a < MaxAmmo; a++)
        {
            Color ac = a < _ammo ? Palette.MarqueeAmber : Palette.AnodizedSteel;
            Raylib.DrawRectangleRounded(new Rectangle(32 + a * 20, GameContext.Height - 74, 13, 34), 0.25f, 4, ac);
        }

        // Tactical Reticle Crosshair
        Vector2 aim = ctx.Input.MousePos.LengthSquared() < 4f ? new Vector2(640f, 340f) : ctx.Input.MousePos;
        Color retCol = _muzzleFlash > 0f ? Palette.WarmIvory : (_ammo == 0 ? Palette.CandyRed : _theme.AccentColor);
        Raylib.DrawCircleLines((int)aim.X, (int)aim.Y, 22f, retCol);
        Raylib.DrawCircleLines((int)aim.X, (int)aim.Y, 6f, Palette.MarqueeAmber);
        Raylib.DrawLineEx(aim - new Vector2(30, 0), aim - new Vector2(10, 0), 2.2f, retCol);
        Raylib.DrawLineEx(aim + new Vector2(10, 0), aim + new Vector2(30, 0), 2.2f, retCol);
        Raylib.DrawLineEx(aim - new Vector2(0, 30), aim - new Vector2(0, 10), 2.2f, retCol);
        Raylib.DrawLineEx(aim + new Vector2(0, 10), aim + new Vector2(0, 30), 2.2f, retCol);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Sector {ctx.Wave}/3 · Ammo {_ammo}/{MaxAmmo}", $"Sektor {ctx.Wave}/3 · Peluru {_ammo}/{MaxAmmo}");
}
