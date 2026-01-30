using System;
using Microsoft.Xna.Framework;

namespace SteamGame.Gameplay;

public readonly struct OrientedRect
{
    public Vector2 Center { get; }
    public Vector2 HalfSize { get; }
    public float Rotation { get; }

    public OrientedRect(Vector2 center, Vector2 halfSize, float rotation)
    {
        Center = center;
        HalfSize = halfSize;
        Rotation = rotation;
    }

    public static OrientedRect FromRectangle(Rectangle rect, float rotation)
    {
        Vector2 center = new(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);
        Vector2 half = new(rect.Width * 0.5f, rect.Height * 0.5f);
        return new OrientedRect(center, half, rotation);
    }

    public static OrientedRect FromPositionSize(Vector2 position, Vector2 size, float rotation)
    {
        Vector2 center = new(position.X + size.X * 0.5f, position.Y + size.Y * 0.5f);
        Vector2 half = new(size.X * 0.5f, size.Y * 0.5f);
        return new OrientedRect(center, half, rotation);
    }

    public Vector2 AxisX => new(MathF.Cos(Rotation), MathF.Sin(Rotation));

    public Vector2 AxisY => new(-MathF.Sin(Rotation), MathF.Cos(Rotation));
}