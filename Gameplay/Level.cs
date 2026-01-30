using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SteamGame.Rendering;

namespace SteamGame.Gameplay;

public sealed class Level
{
    private const int EmitterCellSize = 240;
    private readonly List<PlatformData> _platforms = new();
    private Rectangle _doorBounds;
    private Rectangle _switchBounds;
    private float _doorRotation;
    private float _switchRotation;
    private Vector2 _checkpointPosition;
    private readonly List<HazardData> _hazards = new();
    private readonly List<SpikeTrap> _spikeTraps = new();
    private readonly List<MovingPlatform> _movingPlatforms = new();
    private readonly List<LaserGate> _laserGates = new();
    private readonly List<SteamEmitterData> _steamEmitters = new();
    private readonly Dictionary<Point, List<int>> _steamEmitterGrid = new();
    private readonly RollingRock _rollingRock;
    private readonly float _groundY;
    private bool _rollingRockEnabled;
    private float _timeSeconds;
    private int _currentChapterId;
    private Rectangle _leftWall;
    private Rectangle _rightWall;
    private Rectangle _roof;

    public bool DoorOpen { get; private set; }

    public Level(float groundY)
    {
        _groundY = groundY;
        _rollingRock = new RollingRock(26f, 260f);
        ConfigureDefault(1, 1400f);
    }

    public IReadOnlyList<PlatformData> Platforms => _platforms;
    public IReadOnlyList<SteamEmitterData> SteamEmitters => _steamEmitters;
    public IReadOnlyList<HazardData> Hazards => _hazards;
    public IReadOnlyList<LaserGate> LaserGates => _laserGates;
    public Vector2 CheckpointPosition => _checkpointPosition;
    public Rectangle DoorBounds => _doorBounds;
    public Rectangle SwitchBounds => _switchBounds;

    public IEnumerable<SteamEmitterData> GetSteamEmittersInRect(Rectangle rect)
    {
        if (_steamEmitters.Count == 0)
        {
            yield break;
        }

        int minX = rect.Left / EmitterCellSize;
        int maxX = rect.Right / EmitterCellSize;
        int minY = rect.Top / EmitterCellSize;
        int maxY = rect.Bottom / EmitterCellSize;
        HashSet<int> visited = new();

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Point key = new(x, y);
                if (!_steamEmitterGrid.TryGetValue(key, out List<int> indices))
                {
                    continue;
                }

                foreach (int index in indices)
                {
                    if (index < 0 || index >= _steamEmitters.Count)
                    {
                        continue;
                    }
                    if (!visited.Add(index))
                    {
                        continue;
                    }

                    SteamEmitterData emitter = _steamEmitters[index];
                    if (rect.Intersects(emitter.Bounds))
                    {
                        yield return emitter;
                    }
                }
            }
        }
    }

    public IEnumerable<OrientedRect> GetSolidColliders()
    {
        foreach (PlatformData platform in _platforms)
        {
            yield return OrientedRect.FromRectangle(platform.Bounds, platform.Rotation);
        }

        foreach (MovingPlatform platform in _movingPlatforms)
        {
            yield return OrientedRect.FromRectangle(platform.GetBounds(_timeSeconds), platform.Rotation);
        }

        if (_leftWall.Width > 0)
        {
            yield return OrientedRect.FromRectangle(_leftWall, 0f);
        }

        if (_rightWall.Width > 0)
        {
            yield return OrientedRect.FromRectangle(_rightWall, 0f);
        }

        if (_roof.Width > 0)
        {
            yield return OrientedRect.FromRectangle(_roof, 0f);
        }

        if (!DoorOpen)
        {
            yield return OrientedRect.FromRectangle(_doorBounds, _doorRotation);
        }
    }

    public bool IsPlayerNearSwitch(Rectangle playerBounds)
    {
        Rectangle expanded = _switchBounds;
        expanded.Inflate(40, 40);
        OrientedRect player = OrientedRect.FromRectangle(playerBounds, 0f);
        OrientedRect rect = OrientedRect.FromRectangle(expanded, _switchRotation);
        return Collision2D.Intersects(player, rect);
    }

    public bool IsPlayerInHazard(Rectangle playerBounds)
    {
        OrientedRect player = OrientedRect.FromRectangle(playerBounds, 0f);

        foreach (HazardData hazard in _hazards)
        {
            OrientedRect rect = OrientedRect.FromRectangle(hazard.Bounds, hazard.Rotation);
            if (Collision2D.Intersects(player, rect))
            {
                return true;
            }
        }

        foreach (SpikeTrap trap in _spikeTraps)
        {
            if (!trap.IsActive(_timeSeconds))
            {
                continue;
            }

            OrientedRect rect = OrientedRect.FromRectangle(trap.Bounds, trap.Rotation);
            if (Collision2D.Intersects(player, rect))
            {
                return true;
            }
        }

        foreach (LaserGate gate in _laserGates)
        {
            if (!gate.IsActive(_timeSeconds))
            {
                continue;
            }

            OrientedRect rect = OrientedRect.FromRectangle(gate.Bounds, gate.Rotation);
            if (Collision2D.Intersects(player, rect))
            {
                return true;
            }
        }

        if (_rollingRock.IsActive && _rollingRock.GetBounds().Intersects(playerBounds))
        {
            return true;
        }

        return false;
    }

    public bool IsPlayerInSteam(Rectangle playerBounds)
    {
        foreach (SteamEmitterData emitter in _steamEmitters)
        {
            if (emitter.Bounds.Intersects(playerBounds))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsRockActive => _rollingRock.IsActive;

    public bool ConsumeRockImpact()
    {
        if (!_rollingRockEnabled)
        {
            return false;
        }

        return _rollingRock.ConsumeImpact();
    }

    public bool HasActiveLaser(float timeSeconds)
    {
        foreach (LaserGate gate in _laserGates)
        {
            if (gate.IsActive(timeSeconds))
            {
                return true;
            }
        }

        return false;
    }

    public void ToggleDoor(ComplianceScore score)
    {
        DoorOpen = !DoorOpen;
        score.ApplyDelta(DoorOpen ? 1 : -1);
    }

    public void Reset()
    {
        DoorOpen = false;
        _rollingRock.Reset(new Vector2(-140f, _doorBounds.Bottom - 26f));
        _timeSeconds = 0f;
    }

    public void Update(float deltaSeconds, Rectangle playerBounds, int chapterId)
    {
        _timeSeconds += deltaSeconds;

        if (_rollingRockEnabled)
        {
            _rollingRock.Update(deltaSeconds, playerBounds, 380f, _groundY);
        }
    }

    public void ConfigureForChapter(Chapter chapter)
    {
        ConfigureDefault(chapter.Id, chapter.Goal.X);
    }

    public void ConfigureForChapter(Chapter chapter, ChapterLayout layout)
    {
        _currentChapterId = chapter.Id;
        DoorOpen = false;
        _platforms.Clear();
        _hazards.Clear();
        _spikeTraps.Clear();
        _movingPlatforms.Clear();
        _laserGates.Clear();
        _steamEmitters.Clear();

        _doorBounds = layout.Door;
        _switchBounds = layout.Switch;
        _doorRotation = layout.DoorRotation;
        _switchRotation = layout.SwitchRotation;
        _checkpointPosition = layout.Checkpoint == default ? layout.Goal : layout.Checkpoint;
        _platforms.AddRange(layout.Platforms);
        _hazards.AddRange(layout.Hazards);
        foreach (SpikeTrapData data in layout.Spikes)
        {
            _spikeTraps.Add(SpikeTrap.FromData(data));
        }
        foreach (MovingPlatformData data in layout.MovingPlatforms)
        {
            _movingPlatforms.Add(MovingPlatform.FromData(data));
        }
        foreach (LaserGateData data in layout.LaserGates)
        {
            _laserGates.Add(LaserGate.FromData(data));
        }
        _steamEmitters.AddRange(layout.SteamEmitters);
        _rollingRockEnabled = layout.RollingRock;
        _rollingRock.Reset(new Vector2(_rollingRockEnabled ? -140f : -500f, _doorBounds.Bottom - 26f));

        BuildSteamEmitterGrid();

        SetBoundsWalls();
    }

    private void ConfigureDefault(int chapterId, float goalX)
    {
        _currentChapterId = chapterId;
        _platforms.Clear();
        _hazards.Clear();
        _spikeTraps.Clear();
        _movingPlatforms.Clear();
        _laserGates.Clear();
        _steamEmitters.Clear();

        _platforms.Add(new PlatformData { Bounds = new Rectangle(-600, (int)_groundY, 6200, 400), Rotation = 0f });

        int platformX = 120;
        int[] heights = chapterId % 2 == 0 ? new[] { 80, 120, 110, 150, 130 } : new[] { 90, 140, 100, 170, 120 };
        for (int i = 0; i < 22; i++)
        {
            int height = heights[i % heights.Length];
            _platforms.Add(new PlatformData { Bounds = new Rectangle(platformX, (int)_groundY - height, 240, 20), Rotation = 0f });
            platformX += 260;
        }

        _doorBounds = new Rectangle(1180, (int)_groundY - 200, 60, 200);
        _switchBounds = new Rectangle(940, (int)_groundY - 60, 36, 36);
        _doorRotation = 0f;
        _switchRotation = 0f;
        _checkpointPosition = new Vector2(goalX, _groundY - 54f);

        _hazards.Add(new HazardData { Bounds = new Rectangle(640, (int)_groundY - 10, 120, 10), Rotation = 0f });
        _hazards.Add(new HazardData { Bounds = new Rectangle(1480, (int)_groundY - 10, 120, 10), Rotation = 0f });
        if (chapterId >= 5)
        {
            _hazards.Add(new HazardData { Bounds = new Rectangle(2100, (int)_groundY - 10, 140, 10), Rotation = 0f });
        }
        if (chapterId >= 9)
        {
            _hazards.Add(new HazardData { Bounds = new Rectangle(2840, (int)_groundY - 10, 140, 10), Rotation = 0f });
        }
        if (chapterId >= 12)
        {
            _hazards.Add(new HazardData { Bounds = new Rectangle(3560, (int)_groundY - 10, 140, 10), Rotation = 0f });
        }

        _spikeTraps.Add(new SpikeTrap(new Rectangle(560, (int)_groundY - 20, 60, 20), 2.2f, 0.9f, 0f, 0f));
        _spikeTraps.Add(new SpikeTrap(new Rectangle(860, (int)_groundY - 20, 60, 20), 2.8f, 0.8f, 0.7f, 0f));
        if (chapterId >= 3)
        {
            _spikeTraps.Add(new SpikeTrap(new Rectangle(1320, (int)_groundY - 20, 60, 20), 3.0f, 1.0f, 1.3f, 0f));
        }
        if (chapterId >= 6)
        {
            _spikeTraps.Add(new SpikeTrap(new Rectangle(1880, (int)_groundY - 20, 60, 20), 2.6f, 0.9f, 0.4f, 0f));
        }
        if (chapterId >= 9)
        {
            _spikeTraps.Add(new SpikeTrap(new Rectangle(2460, (int)_groundY - 20, 60, 20), 3.4f, 1.1f, 1.1f, 0f));
        }
        if (chapterId >= 12)
        {
            _spikeTraps.Add(new SpikeTrap(new Rectangle(3120, (int)_groundY - 20, 60, 20), 2.9f, 0.85f, 0.9f, 0f));
        }
        if (chapterId >= 14)
        {
            _spikeTraps.Add(new SpikeTrap(new Rectangle(3740, (int)_groundY - 20, 60, 20), 3.1f, 1.0f, 1.5f, 0f));
        }

        _movingPlatforms.Add(new MovingPlatform(new Rectangle(520, (int)_groundY - 240, 120, 16), 80f, 1.2f, 0f, false));
        if (chapterId >= 4)
        {
            _movingPlatforms.Add(new MovingPlatform(new Rectangle(1640, (int)_groundY - 260, 140, 16), 120f, 1.0f, 0f, true));
        }
        if (chapterId >= 8)
        {
            _movingPlatforms.Add(new MovingPlatform(new Rectangle(2600, (int)_groundY - 220, 140, 16), 140f, 1.3f, 0f, false));
        }

        _laserGates.Add(new LaserGate(new Rectangle(980, (int)_groundY - 120, 20, 120), 2.6f, 1.1f, 0.2f, 0f));
        if (chapterId >= 6)
        {
            _laserGates.Add(new LaserGate(new Rectangle(1880, (int)_groundY - 140, 20, 140), 3.0f, 1.2f, 1.0f, 0f));
        }
        if (chapterId >= 10)
        {
            _laserGates.Add(new LaserGate(new Rectangle(3120, (int)_groundY - 160, 20, 160), 3.2f, 1.3f, 0.6f, 0f));
        }

        _rollingRockEnabled = true;
        _rollingRock.Reset(new Vector2(-140f, _groundY - 26f));

        BuildSteamEmitterGrid();

        SetBoundsWalls();
    }

    private void SetBoundsWalls()
    {
        if (_platforms.Count == 0)
        {
            _leftWall = Rectangle.Empty;
            _rightWall = Rectangle.Empty;
            _roof = new Rectangle(-10000, -3600, 20000, 10);
            return;
        }

        int minX = int.MaxValue;
        int maxRight = int.MinValue;
        int maxBottom = int.MinValue;
        foreach (PlatformData platform in _platforms)
        {
            minX = Math.Min(minX, platform.Bounds.Left);
            maxRight = Math.Max(maxRight, platform.Bounds.Right);
            maxBottom = Math.Max(maxBottom, platform.Bounds.Bottom);
        }

        _leftWall = new Rectangle(minX - 40, -4000, 10, 8000);
        _rightWall = new Rectangle(maxRight + 40, -4000, 10, 8000);
        _roof = new Rectangle(minX - 4000, -3600, (maxRight - minX) + 8000, 10);
    }

    private void BuildSteamEmitterGrid()
    {
        _steamEmitterGrid.Clear();
        for (int i = 0; i < _steamEmitters.Count; i++)
        {
            Rectangle bounds = _steamEmitters[i].Bounds;
            int minX = bounds.Left / EmitterCellSize;
            int maxX = bounds.Right / EmitterCellSize;
            int minY = bounds.Top / EmitterCellSize;
            int maxY = bounds.Bottom / EmitterCellSize;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Point key = new(x, y);
                    if (!_steamEmitterGrid.TryGetValue(key, out List<int> indices))
                    {
                        indices = new List<int>();
                        _steamEmitterGrid[key] = indices;
                    }
                    indices.Add(i);
                }
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, ZonePalette palette, Rectangle? viewRect = null)
    {
        bool useCulling = viewRect.HasValue;
        foreach (PlatformData platform in _platforms)
        {
            DrawRotatedRect(spriteBatch, pixel, platform.Bounds, platform.Rotation, palette.Foreground * 0.9f);
        }

        Color doorColor = DoorOpen ? palette.Light * 0.35f : palette.Accent * 0.9f;
        DrawRotatedRect(spriteBatch, pixel, _doorBounds, _doorRotation, doorColor);

        DrawRotatedRect(spriteBatch, pixel, _switchBounds, _switchRotation, palette.Accent * 0.85f);

        foreach (HazardData hazard in _hazards)
        {
            DrawRotatedRect(spriteBatch, pixel, hazard.Bounds, hazard.Rotation, palette.Accent * 0.9f);
        }

        foreach (SpikeTrap trap in _spikeTraps)
        {
            Color color = trap.IsActive(_timeSeconds) ? palette.Accent : palette.Foreground * 0.35f;
            DrawRotatedRect(spriteBatch, pixel, trap.Bounds, trap.Rotation, color);
        }

        foreach (MovingPlatform platform in _movingPlatforms)
        {
            Rectangle moving = platform.GetBounds(_timeSeconds);
            DrawRotatedRect(spriteBatch, pixel, moving, platform.Rotation, palette.Foreground * 0.75f);
            Rectangle trim = new(moving.X + 6, moving.Y + 3, moving.Width - 12, moving.Height - 6);
            DrawRotatedRect(spriteBatch, pixel, trim, platform.Rotation, palette.Light * 0.2f);
        }

        foreach (LaserGate gate in _laserGates)
        {
            Color color = gate.IsActive(_timeSeconds) ? palette.Accent * 0.9f : palette.Light * 0.2f;
            DrawRotatedRect(spriteBatch, pixel, gate.Bounds, gate.Rotation, color);
        }

        foreach (SteamEmitterData emitter in _steamEmitters)
        {
            if (useCulling && !viewRect!.Value.Intersects(emitter.Bounds))
            {
                continue;
            }

            Rectangle baseRect = new(emitter.Bounds.X, emitter.Bounds.Bottom - 8, emitter.Bounds.Width, 8);
            DrawRotatedRect(spriteBatch, pixel, baseRect, emitter.Rotation, palette.Light * 0.25f);
        }

        if (_rollingRock.IsActive)
        {
            Rectangle rock = _rollingRock.GetBounds();
            spriteBatch.Draw(pixel, rock, palette.Foreground * 0.95f);
            Rectangle highlight = new(rock.X + 6, rock.Y + 6, rock.Width - 12, rock.Height - 12);
            spriteBatch.Draw(pixel, highlight, palette.Light * 0.35f);
        }
    }

    private static void DrawRotatedRect(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, float rotation, Color color)
    {
        Vector2 origin = new(rect.Width * 0.5f, rect.Height * 0.5f);
        Vector2 position = new(rect.X + origin.X, rect.Y + origin.Y);
        spriteBatch.Draw(pixel, position, null, color, rotation, origin, new Vector2(rect.Width, rect.Height), SpriteEffects.None, 0f);
    }
}
