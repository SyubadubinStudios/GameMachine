using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

public enum ParticleShape : byte
{
    Circle = 0,
    Square = 1,
    Spark = 2,
    Ring = 3
}

public struct Particle
{
    public Vector2 Pos;
    public Vector2 Vel;
    public Color Color;
    public Color EndColor;
    public float Life;
    public float MaxLife;
    public float Size;
    public float Drag;
    public float Gravity;
    public ParticleShape Shape;
    public bool Active;
}

public struct Shockwave
{
    public Vector2 Pos;
    public Color Color;
    public float Radius;
    public float MaxRadius;
    public float Life;
    public float MaxLife;
    public float Thickness;
    public bool Active;
}

public struct LightningBolt
{
    public Vector2 Start;
    public Vector2 End;
    public Color Color;
    public float Life;
    public float MaxLife;
    public bool Active;
}

public struct FloatingPopup
{
    public Vector2 Pos;
    public Vector2 Vel;
    public string Text;
    public Color Color;
    public float Life;
    public float MaxLife;
    public float Scale;
    public bool Active;
}

/// <summary>
/// High-performance fixed-buffer VFX pool supporting zero per-frame allocations in hot arcade loops.
/// Implements Fire, Explosion, Lightning, Plasma, Shockwave, Smoke, Debris, Neon Trails, and Weather.
/// </summary>
public sealed class ParticleSystem
{
    private readonly Particle[] _particles;
    private readonly Shockwave[] _shockwaves;
    private readonly LightningBolt[] _bolts;
    private readonly FloatingPopup[] _popups;
    private int _particleCursor;
    private int _shockCursor;
    private int _boltCursor;
    private int _popupCursor;
    private readonly Random _rng = new(1337);

    public int ActiveParticleCount { get; private set; }
    public int Capacity => _particles.Length;

    public ParticleSystem(int capacity = 2048)
    {
        _particles = new Particle[capacity];
        _shockwaves = new Shockwave[64];
        _bolts = new LightningBolt[32];
        _popups = new FloatingPopup[64];
    }

    public void Clear()
    {
        Array.Clear(_particles);
        Array.Clear(_shockwaves);
        Array.Clear(_bolts);
        Array.Clear(_popups);
        ActiveParticleCount = 0;
    }

    public void Emit(Vector2 pos, Vector2 vel, Color color, Color endColor, float life, float size,
                     float drag = 0.96f, float gravity = 0f, ParticleShape shape = ParticleShape.Circle)
    {
        int idx = _particleCursor;
        _particleCursor = (_particleCursor + 1) % _particles.Length;
        _particles[idx] = new Particle
        {
            Pos = pos,
            Vel = vel,
            Color = color,
            EndColor = endColor,
            Life = life,
            MaxLife = life,
            Size = size,
            Drag = drag,
            Gravity = gravity,
            Shape = shape,
            Active = true
        };
    }

    public void SpawnExplosion(Vector2 pos, Color primary, Color secondary, int count = 28, float speed = 260f, float radius = 64f)
    {
        SpawnShockwave(pos, primary, radius, 0.32f, 4f);
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float spd = speed * (0.25f + (float)_rng.NextDouble() * 0.95f);
            Color c = (i & 1) == 0 ? primary : secondary;
            Emit(
                pos,
                new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd),
                c,
                Palette.WithAlpha(c, 0),
                0.28f + (float)_rng.NextDouble() * 0.42f,
                2.5f + (float)_rng.NextDouble() * 5.5f,
                drag: 0.93f,
                gravity: 60f,
                shape: (i % 3 == 0) ? ParticleShape.Spark : ParticleShape.Circle);
        }
    }

    public void SpawnHitSparks(Vector2 pos, Color color, int count = 12, float speed = 240f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float spd = speed * (0.4f + (float)_rng.NextDouble() * 0.8f);
            Emit(pos, new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd),
                 color, Palette.WithAlpha(Palette.WarmIvory, 0),
                 0.16f + (float)_rng.NextDouble() * 0.18f, 3.2f, 0.90f, 0f, ParticleShape.Spark);
        }
    }

    public void SpawnSmoke(Vector2 pos, int count = 6, float speed = 60f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float spd = speed * (0.3f + (float)_rng.NextDouble() * 0.7f);
            Emit(pos, new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd - 20f),
                 new Color(140, 150, 175, 130), new Color(60, 68, 92, 0),
                 0.45f + (float)_rng.NextDouble() * 0.4f, 6f + (float)_rng.NextDouble() * 8f,
                 0.95f, -15f, ParticleShape.Circle);
        }
    }

    public void SpawnDebris(Vector2 pos, Color color, int count = 10, float speed = 220f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float spd = speed * (0.3f + (float)_rng.NextDouble() * 0.8f);
            Emit(pos, new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd - 90f),
                 color, Palette.WithAlpha(color, 0),
                 0.4f + (float)_rng.NextDouble() * 0.45f, 4f + (float)_rng.NextDouble() * 4f,
                 0.97f, 420f, ParticleShape.Square);
        }
    }

    public void SpawnNeonTrail(Vector2 pos, Color color, float size = 5f, float life = 0.22f)
    {
        Emit(pos, Vector2.Zero, Palette.WithAlpha(color, 210), Palette.WithAlpha(color, 0),
             life, size, 1f, 0f, ParticleShape.Circle);
    }

    public void SpawnShockwave(Vector2 pos, Color color, float maxRadius = 85f, float duration = 0.35f, float thickness = 4f)
    {
        int idx = _shockCursor;
        _shockCursor = (_shockCursor + 1) % _shockwaves.Length;
        _shockwaves[idx] = new Shockwave
        {
            Pos = pos,
            Color = color,
            Radius = 6f,
            MaxRadius = maxRadius,
            Life = duration,
            MaxLife = duration,
            Thickness = thickness,
            Active = true
        };
    }

    public void SpawnLightning(Vector2 start, Vector2 end, Color color, float duration = 0.16f)
    {
        int idx = _boltCursor;
        _boltCursor = (_boltCursor + 1) % _bolts.Length;
        _bolts[idx] = new LightningBolt
        {
            Start = start,
            End = end,
            Color = color,
            Life = duration,
            MaxLife = duration,
            Active = true
        };
    }

    public void SpawnPopup(Vector2 pos, string text, Color color, float scale = 1.0f, float duration = 0.85f)
    {
        int idx = _popupCursor;
        _popupCursor = (_popupCursor + 1) % _popups.Length;
        _popups[idx] = new FloatingPopup
        {
            Pos = pos,
            Vel = new Vector2(0f, -52f),
            Text = text,
            Color = color,
            Life = duration,
            MaxLife = duration,
            Scale = scale,
            Active = true
        };
    }

    public void Update(float dt)
    {
        int active = 0;
        float dragPow = dt * 60f;

        for (int i = 0; i < _particles.Length; i++)
        {
            ref Particle p = ref _particles[i];
            if (!p.Active) continue;

            p.Life -= dt;
            if (p.Life <= 0f)
            {
                p.Active = false;
                continue;
            }

            active++;
            float d = MathF.Pow(p.Drag, dragPow);
            p.Vel.X *= d;
            p.Vel.Y = p.Vel.Y * d + p.Gravity * dt;
            p.Pos += p.Vel * dt;
        }
        ActiveParticleCount = active;

        for (int i = 0; i < _shockwaves.Length; i++)
        {
            ref Shockwave s = ref _shockwaves[i];
            if (!s.Active) continue;
            s.Life -= dt;
            if (s.Life <= 0f) { s.Active = false; continue; }
            float t = 1f - (s.Life / s.MaxLife);
            s.Radius = 6f + (s.MaxRadius - 6f) * (1f - (1f - t) * (1f - t));
        }

        for (int i = 0; i < _bolts.Length; i++)
        {
            ref LightningBolt b = ref _bolts[i];
            if (!b.Active) continue;
            b.Life -= dt;
            if (b.Life <= 0f) b.Active = false;
        }

        for (int i = 0; i < _popups.Length; i++)
        {
            ref FloatingPopup f = ref _popups[i];
            if (!f.Active) continue;
            f.Life -= dt;
            if (f.Life <= 0f) { f.Active = false; continue; }
            f.Pos += f.Vel * dt;
            f.Vel *= MathF.Pow(0.94f, dragPow);
        }
    }

    public void Draw(Font popupFont)
    {
        for (int i = 0; i < _shockwaves.Length; i++)
        {
            ref readonly Shockwave s = ref _shockwaves[i];
            if (!s.Active) continue;
            float alpha = Math.Clamp(s.Life / s.MaxLife, 0f, 1f);
            Raylib.DrawRing(s.Pos, MathF.Max(1f, s.Radius - s.Thickness), s.Radius, 0f, 360f, 32, Palette.WithAlphaF(s.Color, alpha * 0.85f));
        }

        for (int i = 0; i < _particles.Length; i++)
        {
            ref readonly Particle p = ref _particles[i];
            if (!p.Active) continue;
            float t = 1f - Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            Color col = Palette.Lerp(p.Color, p.EndColor, t);
            float sz = p.Size * (1f - t * 0.55f);

            switch (p.Shape)
            {
                case ParticleShape.Square:
                    Raylib.DrawRectangleV(p.Pos - new Vector2(sz * 0.5f), new Vector2(sz), col);
                    break;
                case ParticleShape.Spark:
                    Vector2 tail = p.Pos - Vector2.Normalize(p.Vel.LengthSquared() > 1f ? p.Vel : Vector2.UnitX) * (sz * 3.2f);
                    Raylib.DrawLineEx(tail, p.Pos, MathF.Max(1.5f, sz * 0.55f), col);
                    break;
                default:
                    Raylib.DrawCircleV(p.Pos, MathF.Max(1f, sz), col);
                    break;
            }
        }

        for (int i = 0; i < _bolts.Length; i++)
        {
            ref readonly LightningBolt b = ref _bolts[i];
            if (!b.Active) continue;
            float alpha = Math.Clamp(b.Life / b.MaxLife, 0f, 1f);
            Color glow = Palette.WithAlphaF(b.Color, alpha * 0.55f);
            Color core = Palette.WithAlphaF(Palette.WarmIvory, alpha);
            Vector2 prev = b.Start;
            const int segs = 6;
            Vector2 dir = b.End - b.Start;
            Vector2 perp = dir.LengthSquared() > 1f ? Vector2.Normalize(new Vector2(-dir.Y, dir.X)) : Vector2.UnitY;
            for (int s = 1; s <= segs; s++)
            {
                float frac = s / (float)segs;
                Vector2 pt = Vector2.Lerp(b.Start, b.End, frac);
                if (s < segs)
                {
                    float jitter = MathF.Sin((s * 17.3f) + b.Life * 90f) * 14f;
                    pt += perp * jitter;
                }
                Raylib.DrawLineEx(prev, pt, 5.5f, glow);
                Raylib.DrawLineEx(prev, pt, 2.0f, core);
                prev = pt;
            }
        }

        for (int i = 0; i < _popups.Length; i++)
        {
            ref readonly FloatingPopup f = ref _popups[i];
            if (!f.Active || string.IsNullOrEmpty(f.Text)) continue;
            float alpha = Math.Clamp(f.Life / f.MaxLife, 0f, 1f);
            float size = 20f * f.Scale;
            Raylib.DrawTextEx(popupFont, f.Text, f.Pos + new Vector2(1.5f, 1.5f), size, 1f, Palette.WithAlphaF(Color.Black, alpha * 0.7f));
            Raylib.DrawTextEx(popupFont, f.Text, f.Pos, size, 1f, Palette.WithAlphaF(f.Color, alpha));
        }
    }
}
