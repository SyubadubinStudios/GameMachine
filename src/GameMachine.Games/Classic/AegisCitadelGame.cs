using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Classic;

/// <summary>
/// Aegis Citadel (Orbital Defense Reborn) — Missile Command inspired mouse/crosshair
/// interceptor defense protecting 6 glowing neon cities with Orbital EMP Ultimate.
/// </summary>
public sealed class AegisCitadelGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }

    private struct Threat { public Vector2 Start, Pos, Vel; public bool Active; }
    private struct Interceptor { public Vector2 Start, Pos, Target; public float Speed; public bool Active; }
    private struct Blast { public Vector2 Pos; public float Radius, MaxRadius, Life; public bool Active; }

    private readonly Threat[] _threats = new Threat[48];
    private readonly Interceptor[] _shots = new Interceptor[32];
    private readonly Blast[] _blasts = new Blast[32];
    private readonly bool[] _cities = new bool[6];
    private static readonly float[] CityX = { 170f, 320f, 470f, 810f, 960f, 1110f };

    private float _spawnTimer;
    private int _remainingToSpawn;
    private readonly Random _rng = new(404);

    public AegisCitadelGame(GameDescriptor descriptor) => Descriptor = descriptor;

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 6);
        for (int i = 0; i < _cities.Length; i++) _cities[i] = true;
        StartWave(ctx.Wave);
    }

    private void StartWave(int wave)
    {
        Array.Clear(_threats);
        Array.Clear(_shots);
        Array.Clear(_blasts);
        _remainingToSpawn = 14 + wave * 6;
        _spawnTimer = 0.6f;
    }

    public void Update(GameContext ctx, float dt)
    {
        var inp = ctx.Input.P1;
        Vector2 aim = ctx.Input.MousePos;
        aim.Y = Math.Clamp(aim.Y, 68f, GameContext.Height - 95f);

        if (inp.FirePressed)
        {
            LaunchInterceptor(aim, 690f);
            ctx.Audio.PlaySfx(SfxId.Laser, 0.9f, 0.55f);
        }

        if (inp.DashPressed && ctx.TryTriggerDash(0.15f, 1.2f))
        {
            // Rapid triple salvo burst!
            LaunchInterceptor(aim + new Vector2(-45, 0), 760f);
            LaunchInterceptor(aim, 760f);
            LaunchInterceptor(aim + new Vector2(45, 0), 760f);
        }

        if (inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Orbital EMP vaporizes all active incoming warheads
            ctx.Particles.SpawnShockwave(new Vector2(640, 360), Palette.ElectricCobalt, 520f, 0.55f, 8f);
            for (int i = 0; i < _threats.Length; i++)
            {
                if (_threats[i].Active)
                {
                    _threats[i].Active = false;
                    ctx.AddScore(140, _threats[i].Pos);
                    ctx.Particles.SpawnExplosion(_threats[i].Pos, Palette.ElectricCobalt, Palette.PhosphorMint, 14, 180f, 45f);
                }
            }
        }

        // Spawn incoming missiles
        if (_remainingToSpawn > 0)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = MathF.Max(0.32f, 1.05f - ctx.Wave * 0.14f);
                _remainingToSpawn--;
                SpawnThreat(ctx.Wave);
            }
        }

        // Update interceptors
        for (int i = 0; i < _shots.Length; i++)
        {
            ref Interceptor s = ref _shots[i];
            if (!s.Active) continue;
            Vector2 d = s.Target - s.Pos;
            float dist = d.Length();
            if (dist <= s.Speed * dt)
            {
                s.Active = false;
                SpawnBlast(s.Target, 78f);
                ctx.Audio.PlaySfx(SfxId.Explosion, 1.25f, 0.45f);
            }
            else
            {
                s.Pos += (d / dist) * s.Speed * dt;
            }
        }

        // Update blasts
        for (int i = 0; i < _blasts.Length; i++)
        {
            ref Blast b = ref _blasts[i];
            if (!b.Active) continue;
            b.Life -= dt;
            if (b.Life <= 0f) { b.Active = false; continue; }
            float t = 1f - b.Life / 0.65f;
            b.Radius = b.MaxRadius * MathF.Sin(t * MathF.PI);
        }

        // Update threats
        int activeThreats = 0;
        for (int i = 0; i < _threats.Length; i++)
        {
            ref Threat th = ref _threats[i];
            if (!th.Active) continue;
            activeThreats++;
            th.Pos += th.Vel * dt;

            // Blast collision
            for (int b = 0; b < _blasts.Length; b++)
            {
                if (_blasts[b].Active && Physics2D.CircleCircle(th.Pos, 8f, _blasts[b].Pos, _blasts[b].Radius))
                {
                    th.Active = false;
                    ctx.AddScore(180, th.Pos);
                    ctx.Particles.SpawnExplosion(th.Pos, Palette.MarqueeAmber, Palette.PhosphorMint, 16, 200f, 52f);
                    SpawnBlast(th.Pos, 56f);
                    break;
                }
            }
            if (!th.Active) continue;

            if (th.Pos.Y >= GameContext.Height - 54f)
            {
                th.Active = false;
                ctx.Particles.SpawnExplosion(th.Pos, Palette.CandyRed, Palette.SunsetCoral, 28, 260f, 90f);
                ctx.CameraFx.AddTrauma(0.55f);
                for (int c = 0; c < _cities.Length; c++)
                {
                    if (_cities[c] && MathF.Abs(th.Pos.X - CityX[c]) < 56f)
                    {
                        _cities[c] = false;
                        ctx.RegisterPlayerDamage(new Vector2(CityX[c], GameContext.Height - 60f));
                        break;
                    }
                }
            }
        }

        ctx.Lives = _cities.Count(c => c);
        if (ctx.Lives <= 0) ctx.TriggerGameOver();
        else if (_remainingToSpawn == 0 && activeThreats == 0)
        {
            ctx.Wave++;
            ctx.AddScore(ctx.Lives * 250, new Vector2(640, 260));
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 4) ctx.TriggerVictory();
            else StartWave(ctx.Wave);
        }
    }

    private void LaunchInterceptor(Vector2 target, float speed)
    {
        for (int i = 0; i < _shots.Length; i++)
        {
            if (_shots[i].Active) continue;
            Vector2 start = new(640f, GameContext.Height - 62f);
            _shots[i] = new Interceptor { Start = start, Pos = start, Target = target, Speed = speed, Active = true };
            return;
        }
    }

    private void SpawnBlast(Vector2 pos, float maxR)
    {
        for (int i = 0; i < _blasts.Length; i++)
        {
            if (_blasts[i].Active) continue;
            _blasts[i] = new Blast { Pos = pos, Radius = 6f, MaxRadius = maxR, Life = 0.65f, Active = true };
            return;
        }
    }

    private void SpawnThreat(int wave)
    {
        for (int i = 0; i < _threats.Length; i++)
        {
            if (_threats[i].Active) continue;
            Vector2 start = new((float)_rng.Next(80, GameContext.Width - 80), 58f);
            float tx = CityX[_rng.Next(CityX.Length)];
            Vector2 tgt = new(tx, GameContext.Height - 54f);
            float spd = 85f + wave * 24f + (float)_rng.NextDouble() * 35f;
            _threats[i] = new Threat { Start = start, Pos = start, Vel = Physics2D.SafeNormalize(tgt - start) * spd, Active = true };
            return;
        }
    }

    public void Render(GameContext ctx)
    {
        DrawHelpers.DrawGridBackdrop(GameContext.Width, GameContext.Height, ctx.ElapsedSeconds, Palette.ElectricCobalt);

        // Ground & Citadel Cannon
        Raylib.DrawRectangle(0, GameContext.Height - 54, GameContext.Width, 54, Palette.AnodizedSteel);
        Raylib.DrawTriangle(new Vector2(640, GameContext.Height - 86), new Vector2(605, GameContext.Height - 50), new Vector2(675, GameContext.Height - 50), Palette.MarqueeAmber);

        // 6 Neon Cities
        for (int c = 0; c < _cities.Length; c++)
        {
            if (!_cities[c]) continue;
            float cx = CityX[c];
            float y = GameContext.Height - 54f;
            Raylib.DrawRectangle((int)(cx - 32), (int)(y - 26), 18, 26, Palette.ElectricCobalt);
            Raylib.DrawRectangle((int)(cx - 10), (int)(y - 42), 20, 42, Palette.PhosphorMint);
            Raylib.DrawRectangle((int)(cx + 14), (int)(y - 22), 18, 22, Palette.ElectricCobalt);
        }

        // Threats
        for (int i = 0; i < _threats.Length; i++)
        {
            if (!_threats[i].Active) continue;
            Raylib.DrawLineEx(_threats[i].Start, _threats[i].Pos, 2f, Palette.WithAlpha(Palette.CandyRed, 150));
            Raylib.DrawCircleV(_threats[i].Pos, 5f, Palette.CandyRed);
        }

        // Interceptors
        for (int i = 0; i < _shots.Length; i++)
        {
            if (!_shots[i].Active) continue;
            Raylib.DrawLineEx(_shots[i].Start, _shots[i].Pos, 2.2f, Palette.PhosphorMint);
            Raylib.DrawCircleV(_shots[i].Pos, 4f, Palette.WarmIvory);
        }

        // Blasts
        for (int i = 0; i < _blasts.Length; i++)
        {
            if (!_blasts[i].Active) continue;
            Raylib.DrawCircleV(_blasts[i].Pos, _blasts[i].Radius, Palette.WithAlpha(Palette.MarqueeAmber, 125));
            Raylib.DrawCircleLines((int)_blasts[i].Pos.X, (int)_blasts[i].Pos.Y, _blasts[i].Radius, Palette.WarmIvory);
        }

        // Crosshair
        Vector2 aim = ctx.Input.MousePos;
        Raylib.DrawCircleLines((int)aim.X, (int)aim.Y, 16f, Palette.MarqueeAmber);
        Raylib.DrawLine((int)aim.X - 22, (int)aim.Y, (int)aim.X + 22, (int)aim.Y, Palette.MarqueeAmber);
        Raylib.DrawLine((int)aim.X, (int)aim.Y - 22, (int)aim.X, (int)aim.Y + 22, Palette.MarqueeAmber);

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Cities Intact: {ctx.Lives}/6 · Wave {ctx.Wave}/4", $"Kota Aman: {ctx.Lives}/6 · Gelombang {ctx.Wave}/4");
}
