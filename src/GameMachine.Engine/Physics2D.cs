using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Fast, zero-allocation arcade collision and steering math helpers.
/// </summary>
public static class Physics2D
{
    public static bool CircleCircle(Vector2 a, float ra, Vector2 b, float rb)
    {
        float r = ra + rb;
        return Vector2.DistanceSquared(a, b) <= r * r;
    }

    public static bool CircleRect(Vector2 center, float radius, Rectangle rect)
    {
        float cx = Math.Clamp(center.X, rect.X, rect.X + rect.Width);
        float cy = Math.Clamp(center.Y, rect.Y, rect.Y + rect.Height);
        float dx = center.X - cx;
        float dy = center.Y - cy;
        return dx * dx + dy * dy <= radius * radius;
    }

    public static bool RectRect(Rectangle a, Rectangle b)
    {
        return a.X < b.X + b.Width && a.X + a.Width > b.X &&
               a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
    }

    public static Vector2 WrapPosition(Vector2 pos, float minX, float maxX, float minY, float maxY)
    {
        if (pos.X < minX) pos.X = maxX;
        else if (pos.X > maxX) pos.X = minX;
        if (pos.Y < minY) pos.Y = maxY;
        else if (pos.Y > maxY) pos.Y = minY;
        return pos;
    }

    public static float MoveToward(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta) return target;
        return current + MathF.Sign(target - current) * maxDelta;
    }

    public static Vector2 SafeNormalize(Vector2 v)
    {
        float lenSq = v.LengthSquared();
        return lenSq > 0.0001f ? v / MathF.Sqrt(lenSq) : Vector2.Zero;
    }
}
