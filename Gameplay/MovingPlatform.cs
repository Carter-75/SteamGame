using System;
using Microsoft.Xna.Framework;

namespace SteamGame.Gameplay;

public sealed class MovingPlatform
{
    private readonly Rectangle _baseBounds;
    private readonly float _amplitude;
    private readonly float _speed;
    private readonly float _rotation;
    private readonly bool _vertical;

    public MovingPlatform(Rectangle bounds, float amplitude, float speed, float rotation, bool vertical)
    {
        _baseBounds = bounds;
        _amplitude = amplitude;
        _speed = speed;
        _rotation = rotation;
        _vertical = vertical;
    }

    public Rectangle GetBounds(float timeSeconds)
    {
        float offset = MathF.Sin(timeSeconds * _speed - MathF.PI * 0.5f) * _amplitude;
        if (_vertical)
        {
            return new Rectangle(_baseBounds.X, _baseBounds.Y + (int)offset, _baseBounds.Width, _baseBounds.Height);
        }

        return new Rectangle(_baseBounds.X + (int)offset, _baseBounds.Y, _baseBounds.Width, _baseBounds.Height);
    }

    public float Rotation => _rotation;

    public static MovingPlatform FromData(MovingPlatformData data)
    {
        return new MovingPlatform(data.Bounds, data.Amplitude, data.Speed, data.Rotation, data.Vertical);
    }
}
