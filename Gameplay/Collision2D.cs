using System;
using Microsoft.Xna.Framework;

namespace SteamGame.Gameplay;

public static class Collision2D
{
    public static bool Intersects(OrientedRect a, OrientedRect b)
    {
        return TryGetMTV(a, b, out _);
    }

    public static bool TryGetMTV(OrientedRect a, OrientedRect b, out Vector2 mtv)
    {
        Vector2[] axes =
        {
            a.AxisX,
            a.AxisY,
            b.AxisX,
            b.AxisY
        };

        float minOverlap = float.MaxValue;
        Vector2 minAxis = Vector2.Zero;

        foreach (Vector2 axis in axes)
        {
            float overlap = GetOverlap(a, b, axis);
            if (overlap <= 0f)
            {
                mtv = Vector2.Zero;
                return false;
            }

            if (overlap < minOverlap)
            {
                minOverlap = overlap;
                minAxis = axis;
            }
        }

        Vector2 direction = b.Center - a.Center;
        float sign = Vector2.Dot(direction, minAxis) > 0f ? -1f : 1f;
        mtv = minAxis * (minOverlap * sign);
        return true;
    }

    private static float GetOverlap(OrientedRect a, OrientedRect b, Vector2 axis)
    {
        axis = Vector2.Normalize(axis);
        Project(a, axis, out float minA, out float maxA);
        Project(b, axis, out float minB, out float maxB);
        return MathF.Min(maxA, maxB) - MathF.Max(minA, minB);
    }

    private static void Project(OrientedRect rect, Vector2 axis, out float min, out float max)
    {
        Vector2 center = rect.Center;
        Vector2 axisX = rect.AxisX * rect.HalfSize.X;
        Vector2 axisY = rect.AxisY * rect.HalfSize.Y;

        Vector2 p1 = center + axisX + axisY;
        Vector2 p2 = center + axisX - axisY;
        Vector2 p3 = center - axisX + axisY;
        Vector2 p4 = center - axisX - axisY;

        float d1 = Vector2.Dot(p1, axis);
        float d2 = Vector2.Dot(p2, axis);
        float d3 = Vector2.Dot(p3, axis);
        float d4 = Vector2.Dot(p4, axis);

        min = MathF.Min(MathF.Min(d1, d2), MathF.Min(d3, d4));
        max = MathF.Max(MathF.Max(d1, d2), MathF.Max(d3, d4));
    }
}