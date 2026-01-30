using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SteamGame.Rendering;

public sealed class ParticleSystem
{
    private const int MaxPoolSize = 4000;
    private readonly List<Particle> _particles = new();
    private readonly Stack<Particle> _pool = new();
    private readonly Random _random = new();

    public int MaxParticles { get; set; } = 2600;

    public int Count => _particles.Count;

    public void EmitFromArea(ParticleStyle style, Rectangle area, float deltaSeconds, float intensity = 1f)
    {
        float countF = style.SpawnRate * deltaSeconds * intensity;
        int count = Math.Clamp((int)MathF.Round(countF), 0, 24);
        int available = Math.Max(0, MaxParticles - _particles.Count);
        if (available <= 0)
        {
            return;
        }
        if (count > available)
        {
            count = available;
        }
        for (int i = 0; i < count; i++)
        {
            Spawn(style, area);
        }
    }

    public void Update(float deltaSeconds)
    {
        Update(deltaSeconds, float.NaN);
    }

    public void Update(float deltaSeconds, float groundY)
    {
        bool fadeNearGround = !float.IsNaN(groundY);
        float fadeStart = groundY - 32f;
        float fadeRange = 32f;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= deltaSeconds;
            if (p.Life <= 0f)
            {
                if (_pool.Count < MaxPoolSize)
                {
                    _pool.Push(p);
                }
                _particles.RemoveAt(i);
                continue;
            }

            p.Velocity *= 1f - p.Drag * deltaSeconds;
            p.Position += p.Velocity * deltaSeconds;

            if (fadeNearGround && p.Position.Y >= fadeStart)
            {
                float t = MathHelper.Clamp((p.Position.Y - fadeStart) / fadeRange, 0f, 1f);
                p.Alpha = MathHelper.Clamp(p.Alpha - deltaSeconds * (0.6f + 1.2f * t), 0f, 1f);
            }

            _particles[i] = p;
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        foreach (Particle p in _particles)
        {
            Rectangle rect = new((int)p.Position.X, (int)p.Position.Y, (int)p.Size, (int)p.Size);
            spriteBatch.Draw(pixel, rect, p.BaseColor * p.Alpha);
        }
    }

    private void Spawn(ParticleStyle style, Rectangle area)
    {
        float x = area.X + (float)_random.NextDouble() * area.Width;
        float y = area.Y + (float)_random.NextDouble() * area.Height;
        Vector2 velocity = new(
            MathHelper.Lerp(style.MinVelocity.X, style.MaxVelocity.X, (float)_random.NextDouble()),
            MathHelper.Lerp(style.MinVelocity.Y, style.MaxVelocity.Y, (float)_random.NextDouble()));
        float size = MathHelper.Lerp(style.MinSize, style.MaxSize, (float)_random.NextDouble());
        float life = MathHelper.Lerp(style.MinLife, style.MaxLife, (float)_random.NextDouble());

        Particle particle = _pool.Count > 0 ? _pool.Pop() : new Particle();
        particle.Position = new Vector2(x, y);
        particle.Velocity = velocity;
        particle.Size = size;
        particle.Life = life;
        particle.BaseColor = style.Color;
        particle.Alpha = style.Alpha;
        particle.Drag = style.Drag;
        _particles.Add(particle);
    }

    private struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Size;
        public float Life;
        public Color BaseColor;
        public float Alpha;
        public float Drag;
    }
}

public readonly struct ParticleStyle
{
    public Color Color { get; }
    public float Alpha { get; }
    public Vector2 MinVelocity { get; }
    public Vector2 MaxVelocity { get; }
    public float MinSize { get; }
    public float MaxSize { get; }
    public float MinLife { get; }
    public float MaxLife { get; }
    public float SpawnRate { get; }
    public float Drag { get; }

    public ParticleStyle(
        Color color,
        float alpha,
        Vector2 minVelocity,
        Vector2 maxVelocity,
        float minSize,
        float maxSize,
        float minLife,
        float maxLife,
        float spawnRate,
        float drag)
    {
        Color = color;
        Alpha = alpha;
        MinVelocity = minVelocity;
        MaxVelocity = maxVelocity;
        MinSize = minSize;
        MaxSize = maxSize;
        MinLife = minLife;
        MaxLife = maxLife;
        SpawnRate = spawnRate;
        Drag = drag;
    }
}
