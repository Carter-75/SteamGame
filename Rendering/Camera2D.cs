using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SteamGame.Rendering;

public sealed class Camera2D
{
    public Vector2 Position { get; private set; }
    public float Zoom { get; set; } = 1f;
    public float SmoothSpeed { get; set; } = 6f;
    public Vector2 ShakeOffset { get; set; }

    public void Snap(Vector2 target)
    {
        Position = target;
    }

    public void Update(Vector2 target, float deltaTime)
    {
        float t = 1f - MathF.Exp(-SmoothSpeed * deltaTime);
        Position = Vector2.Lerp(Position, target, t);
    }

    public Matrix GetTransform(Viewport viewport)
    {
        Vector2 effective = Position + ShakeOffset;
        return Matrix.CreateTranslation(-effective.X, -effective.Y, 0f) *
               Matrix.CreateTranslation(viewport.Width * 0.5f, viewport.Height * 0.5f, 0f) *
               Matrix.CreateScale(Zoom, Zoom, 1f);
    }
}
