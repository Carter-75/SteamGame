using Microsoft.Xna.Framework;

namespace SteamGame.Gameplay;

public sealed class LaserGate
{
    private readonly Rectangle _bounds;
    private readonly float _cycleSeconds;
    private readonly float _activeSeconds;
    private readonly float _offsetSeconds;
    private readonly float _rotation;

    public LaserGate(Rectangle bounds, float cycleSeconds, float activeSeconds, float offsetSeconds, float rotation)
    {
        _bounds = bounds;
        _cycleSeconds = cycleSeconds;
        _activeSeconds = activeSeconds;
        _offsetSeconds = offsetSeconds;
        _rotation = rotation;
    }

    public Rectangle Bounds => _bounds;
    public float Rotation => _rotation;

    public bool IsActive(float timeSeconds)
    {
        float t = (timeSeconds + _offsetSeconds) % _cycleSeconds;
        return t <= _activeSeconds;
    }

    public static LaserGate FromData(LaserGateData data)
    {
        return new LaserGate(data.Bounds, data.CycleSeconds, data.ActiveSeconds, data.OffsetSeconds, data.Rotation);
    }
}
