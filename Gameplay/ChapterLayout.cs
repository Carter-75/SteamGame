using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SteamGame.Rendering;

namespace SteamGame.Gameplay;

public sealed class ChapterLayout
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public ZoneId Zone { get; set; }
    public Vector2 Spawn { get; set; }
    public Vector2 Checkpoint { get; set; }
    public Vector2 Goal { get; set; }
    public Rectangle Door { get; set; }
    public Rectangle Switch { get; set; }
    public float DoorRotation { get; set; }
    public float SwitchRotation { get; set; }
    public bool RollingRock { get; set; }
    public float Brightness { get; set; } = -1f;
    public int ShaderId { get; set; }
    public Vector2 SpawnSize { get; set; } = new(28f, 54f);
    public Vector2 GoalSize { get; set; } = new(28f, 54f);
    public Vector2 CheckpointSize { get; set; } = new(28f, 54f);
    public float SpawnRotation { get; set; }
    public float GoalRotation { get; set; }
    public float CheckpointRotation { get; set; }
    public List<PlatformData> Platforms { get; set; } = new();
    public List<HazardData> Hazards { get; set; } = new();
    public List<SpikeTrapData> Spikes { get; set; } = new();
    public List<MovingPlatformData> MovingPlatforms { get; set; } = new();
    public List<LaserGateData> LaserGates { get; set; } = new();
    public List<SteamEmitterData> SteamEmitters { get; set; } = new();
}

public sealed class HazardData
{
    public Rectangle Bounds { get; set; }
    public float Rotation { get; set; }
}

public sealed class SpikeTrapData
{
    public Rectangle Bounds { get; set; }
    public float CycleSeconds { get; set; }
    public float ActiveSeconds { get; set; }
    public float OffsetSeconds { get; set; }
    public float Rotation { get; set; }
}

public sealed class PlatformData
{
    public Rectangle Bounds { get; set; }
    public float Rotation { get; set; }
}

public sealed class MovingPlatformData
{
    public Rectangle Bounds { get; set; }
    public float Amplitude { get; set; }
    public float Speed { get; set; }
    public float Rotation { get; set; }
    public bool Vertical { get; set; }
}

public sealed class LaserGateData
{
    public Rectangle Bounds { get; set; }
    public float CycleSeconds { get; set; }
    public float ActiveSeconds { get; set; }
    public float OffsetSeconds { get; set; }
    public float Rotation { get; set; }
}

public sealed class SteamEmitterData
{
    public Rectangle Bounds { get; set; }
    public float Intensity { get; set; } = 1f;
    public float Rotation { get; set; }
}
