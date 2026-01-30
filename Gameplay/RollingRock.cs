using Microsoft.Xna.Framework;

namespace SteamGame.Gameplay;

public sealed class RollingRock
{
    private Vector2 _position;
    private float _velocityY;
    private readonly float _radius;
    private readonly float _speed;
    private bool _active;
    private bool _justHitGround;
    private const float Gravity = 2400f;

    public RollingRock(float radius, float speed)
    {
        _radius = radius;
        _speed = speed;
    }

    public bool IsActive => _active;

    public void Reset(Vector2 spawn)
    {
        _position = spawn;
        _velocityY = 0f;
        _active = false;
        _justHitGround = false;
    }

    public void Update(float deltaSeconds, Rectangle playerBounds, float triggerX, float groundY)
    {
        if (!_active && playerBounds.X >= triggerX)
        {
            _active = true;
        }

        if (_active)
        {
            _position.X += _speed * deltaSeconds;
            _velocityY += Gravity * deltaSeconds;
            _position.Y += _velocityY * deltaSeconds;

            float floor = groundY - _radius;
            if (_position.Y >= floor)
            {
                _position.Y = floor;
                if (_velocityY > 0f)
                {
                    _justHitGround = true;
                }
                _velocityY = 0f;
            }
        }
    }

    public bool ConsumeImpact()
    {
        if (_justHitGround)
        {
            _justHitGround = false;
            return true;
        }

        return false;
    }

    public Rectangle GetBounds()
    {
        int size = (int)(_radius * 2f);
        return new Rectangle((int)(_position.X - _radius), (int)(_position.Y - _radius), size, size);
    }

    public Vector2 Position => _position;
    public float Radius => _radius;
}
