#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SteamGame.Rendering;
using SteamGame.UI;

namespace SteamGame.Gameplay;

public sealed class CreatorMode
{
    private const int InitialChapters = 1;
    private const float SelectionMoveSpeed = 220f;
    private static readonly string[] NamePool =
    {
        "ECHO WARD",
        "SILENT GRID",
        "GHOSTLINE",
        "COLD CIRCUIT",
        "NULL HORIZON",
        "OBSERVER RUN",
        "IRON VEIL",
        "GLASS DUST",
        "STATIC FALL",
        "NIGHT PROTOCOL",
        "SABLE SPINE",
        "ECLIPSE DOCK",
        "HALO LOCK",
        "EMBER TRACE",
        "FAULT CANAL",
        "RADIO VAULT",
        "ASHEN LOOP",
        "MIRROR RING",
        "GRAVITY SCAR",
        "FROST SIGNAL",
        "NEON GRAVE",
        "SHADOW ARRAY",
        "CHROME HOLLOW",
        "TIDAL VAULT",
        "DRIFT NODE",
        "BROKEN LENS",
        "STILLWATER",
        "RUST QUARRY",
        "ION WAKE",
        "DUSK RAIL",
        "PHANTOM YARD",
        "BRIGHT DEBT",
        "MONOLITH HUSH",
        "GRIT TEMPLE",
        "SPECTER BAY",
        "QUIET FORGE",
        "CIPHER FIELD",
        "CINDER BRIDGE",
        "FAR SIGNAL",
        "GLITCH GARDEN",
        "ARC CHAMBER",
        "DARKWAVE",
        "VANTAGE LOCK",
        "EON PLAZA",
        "TREMOR LINE",
        "NOVA RUNOFF",
        "BLACKWELL",
        "CHILL PLATFORM",
        "ZERO FATHOM",
        "AFTERGLOW"
    };
    private readonly List<ChapterLayout> _layouts = new();
    private int _currentIndex;
    private Tool _tool = Tool.Platform;
    private Vector2 _cameraTarget;
    private bool _reloadRequested;
    private bool _exitRequested;
    private MenuMode _menuMode = MenuMode.Normal;
    private int _menuWidth = 260;
    private int _menuScroll;
    private bool _isResizingMenu;
    private int _resizeStartX;
    private int _resizeStartWidth;
    private bool _isSelecting;
    private Point _selectStart;
    private Rectangle _selectionWorldRect;
    private readonly List<OverlayElement> _selection = new();
    private int _nameIndex = 1;
    private bool _tooltipsEnabled = true;
    private bool _chapterMenuOpen;
    private int _chapterMenuIndex;
    private float _autoSaveTimer;
    private bool _autoSaveDirty;

    public CreatorMode(float groundY)
    {
        for (int i = 1; i <= InitialChapters; i++)
        {
            ChapterLayout layout = new()
            {
                Id = i,
            Title = GetNameByIndex(i - 1),
                Zone = ZoneId.DormantMorning,
                Spawn = new Vector2(140f, groundY - 54f),
                Checkpoint = new Vector2(140f, groundY - 54f),
                Goal = new Vector2(1400f, groundY - 54f),
                Door = new Rectangle(1180, (int)groundY - 200, 60, 200),
                Switch = new Rectangle(940, (int)groundY - 60, 36, 36),
                RollingRock = false,
                ShaderId = ShaderLibrary.GetDefaultForZone(ZoneId.DormantMorning),
                SpawnSize = new Vector2(28f, 54f),
                GoalSize = new Vector2(28f, 54f),
                CheckpointSize = new Vector2(28f, 54f)
            };
            layout.Platforms.Add(new PlatformData { Bounds = new Rectangle(-600, (int)groundY, 6200, 400), Rotation = 0f });
            _layouts.Add(layout);
        }
    }

    public ChapterLayout Current => _layouts[_currentIndex];
    public IReadOnlyList<ChapterLayout> Layouts => _layouts;
    public Vector2 CameraTarget => _cameraTarget;

    public void Update(InputState input, float deltaSeconds, Viewport viewport, Matrix cameraTransform)
    {
        UpdateAutoSave(deltaSeconds);
        HandleMenu(input, deltaSeconds, viewport, cameraTransform);

        if (input.ScrollDelta != 0)
        {
            if (IsPointInMenu(input.MousePosition, viewport, _menuMode, _menuWidth, _menuScroll))
            {
                AdjustMenuScroll(input.ScrollDelta, viewport);
            }
            else
            {
                TryAdjustHovered(input, cameraTransform, input.ScrollDelta);
            }
        }

        HandleSelectionAndPlacement(input, viewport, cameraTransform);
        HandleSelectionMovement(input, deltaSeconds);

        if (input.IsNewKeyPress(Microsoft.Xna.Framework.Input.Keys.Delete)
            || input.IsNewKeyPress(Microsoft.Xna.Framework.Input.Keys.Back))
        {
            if (!RemoveHovered(input, cameraTransform))
            {
                RemoveSelected();
            }
        }

        AutoPlaceSpawnAndGoal(Current);
        AutoPlaceCheckpoint(Current);
    }

    public void DrawOverlay(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport)
    {
        DrawLayoutOverlay(spriteBatch, pixel, palette, Current);

        DrawMenu(spriteBatch, pixel, font, palette, viewport);
    }

    private sealed record OverlayPropertyInfo(
        PropertyInfo Property,
        bool IsCollection,
        PropertyInfo? ItemBoundsProperty,
        PropertyInfo? ItemRotationProperty,
        PropertyInfo? SingleRotationProperty,
        string Key);

    private static readonly List<OverlayPropertyInfo> OverlayProperties = BuildOverlayProperties();

    private static List<OverlayPropertyInfo> BuildOverlayProperties()
    {
        List<OverlayPropertyInfo> properties = new();
        PropertyInfo[] props = typeof(ChapterLayout).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        Array.Sort(props, (left, right) => string.Compare(left.Name, right.Name, StringComparison.Ordinal));
        foreach (PropertyInfo prop in props)
        {
            if (prop.PropertyType == typeof(Rectangle))
            {
                PropertyInfo? rotationProp = typeof(ChapterLayout).GetProperty($"{prop.Name}Rotation", BindingFlags.Public | BindingFlags.Instance);
                if (rotationProp != null && rotationProp.PropertyType != typeof(float))
                {
                    rotationProp = null;
                }

                properties.Add(new OverlayPropertyInfo(prop, false, null, null, rotationProp, prop.Name));
                continue;
            }

            if (prop.PropertyType == typeof(string))
            {
                continue;
            }

            if (!typeof(IEnumerable).IsAssignableFrom(prop.PropertyType))
            {
                continue;
            }

            if (!prop.PropertyType.IsGenericType)
            {
                continue;
            }

            Type itemType = prop.PropertyType.GetGenericArguments()[0];
            PropertyInfo? boundsProp = itemType.GetProperty("Bounds", BindingFlags.Public | BindingFlags.Instance);
            if (boundsProp == null || boundsProp.PropertyType != typeof(Rectangle))
            {
                continue;
            }

            PropertyInfo? itemRotationProp = itemType.GetProperty("Rotation", BindingFlags.Public | BindingFlags.Instance);
            if (itemRotationProp != null && itemRotationProp.PropertyType != typeof(float))
            {
                itemRotationProp = null;
            }

            properties.Add(new OverlayPropertyInfo(prop, true, boundsProp, itemRotationProp, null, prop.Name));
        }

        return properties;
    }

    private void DrawLayoutOverlay(SpriteBatch spriteBatch, Texture2D pixel, ZonePalette palette, ChapterLayout layout)
    {
        foreach (OverlayPropertyInfo info in OverlayProperties)
        {
            if (!info.IsCollection)
            {
                Rectangle rect = (Rectangle)info.Property.GetValue(layout)!;
                if (rect == Rectangle.Empty)
                {
                    continue;
                }

                float rotation = info.SingleRotationProperty != null
                    ? (float)info.SingleRotationProperty.GetValue(layout)!
                    : 0f;
                Color color = ResolveOverlayColor(info.Key, palette);
                DrawRotatedRect(spriteBatch, pixel, rect, rotation, color);
                continue;
            }

            IEnumerable? items = info.Property.GetValue(layout) as IEnumerable;
            if (items == null)
            {
                continue;
            }

            foreach (object item in items)
            {
                Rectangle rect = (Rectangle)info.ItemBoundsProperty!.GetValue(item)!;
                if (rect == Rectangle.Empty)
                {
                    continue;
                }

                float rotation = info.ItemRotationProperty != null
                    ? (float)info.ItemRotationProperty.GetValue(item)!
                    : 0f;
                Color color = ResolveOverlayColor(info.Key, palette);
                DrawRotatedRect(spriteBatch, pixel, rect, rotation, color);
            }
        }
    }

    private static Color ResolveOverlayColor(string key, ZonePalette palette)
    {
        int bucket = Math.Abs(GetStableHashCode(key)) % 3;
        Color baseColor = bucket switch
        {
            0 => palette.Foreground,
            1 => palette.Accent,
            _ => palette.Light
        };

        return baseColor * 0.85f;
    }

    private readonly record struct OverlayElement(OverlayPropertyInfo Info, object? Item, Rectangle Bounds);

    private IEnumerable<OverlayElement> EnumerateOverlayElements(ChapterLayout layout)
    {
        foreach (OverlayPropertyInfo info in OverlayProperties)
        {
            if (!info.IsCollection)
            {
                Rectangle rect = (Rectangle)info.Property.GetValue(layout)!;
                if (rect == Rectangle.Empty)
                {
                    continue;
                }

                yield return new OverlayElement(info, null, rect);
                continue;
            }

            IEnumerable? items = info.Property.GetValue(layout) as IEnumerable;
            if (items == null)
            {
                continue;
            }

            foreach (object item in items)
            {
                Rectangle rect = (Rectangle)info.ItemBoundsProperty!.GetValue(item)!;
                if (rect == Rectangle.Empty)
                {
                    continue;
                }

                yield return new OverlayElement(info, item, rect);
            }
        }
    }

    private static bool TryGetElementRotation(ChapterLayout layout, OverlayElement element, out float rotation)
    {
        if (element.Item != null && element.Info.ItemRotationProperty != null)
        {
            rotation = (float)element.Info.ItemRotationProperty.GetValue(element.Item)!;
            return true;
        }

        if (element.Item == null && element.Info.SingleRotationProperty != null)
        {
            rotation = (float)element.Info.SingleRotationProperty.GetValue(layout)!;
            return true;
        }

        rotation = 0f;
        return false;
    }

    private static void SetElementRotation(ChapterLayout layout, OverlayElement element, float rotation)
    {
        if (element.Item != null && element.Info.ItemRotationProperty != null)
        {
            element.Info.ItemRotationProperty.SetValue(element.Item, rotation);
            return;
        }

        if (element.Item == null && element.Info.SingleRotationProperty != null)
        {
            element.Info.SingleRotationProperty.SetValue(layout, rotation);
        }
    }

    private static void SetElementBounds(ChapterLayout layout, OverlayElement element, Rectangle bounds)
    {
        if (element.Item != null)
        {
            element.Info.ItemBoundsProperty!.SetValue(element.Item, bounds);
            return;
        }

        element.Info.Property.SetValue(layout, bounds);
    }

    private static bool RemoveElement(ChapterLayout layout, OverlayElement element)
    {
        if (element.Item != null)
        {
            if (element.Info.Property.GetValue(layout) is IList list)
            {
                if (list.Contains(element.Item))
                {
                    list.Remove(element.Item);
                    return true;
                }

                return false;
            }

            return false;
        }

        element.Info.Property.SetValue(layout, Rectangle.Empty);
        return true;
    }

    private void UpdateSelectionBounds(OverlayElement element, Rectangle bounds)
    {
        for (int i = 0; i < _selection.Count; i++)
        {
            if (ElementsEqual(_selection[i], element))
            {
                _selection[i] = _selection[i] with { Bounds = bounds };
            }
        }
    }

    private static bool ElementsEqual(OverlayElement left, OverlayElement right)
    {
        if (left.Item == null && right.Item == null)
        {
            return left.Info.Property == right.Info.Property;
        }

        return ReferenceEquals(left.Item, right.Item) && left.Info.Property == right.Info.Property;
    }

    private static int GetStableHashCode(string value)
    {
        unchecked
        {
            int hash = 23;
            foreach (char ch in value)
            {
                hash = (hash * 31) + ch;
            }
            return hash;
        }
    }

    public void Save()
    {
        ChapterStorage.Save(_layouts);
        _reloadRequested = true;
        _autoSaveDirty = false;
    }

    public void Export()
    {
        ChapterStorage.Export(_layouts);
    }

    public void ExportCode()
    {
        ChapterStorage.ExportCode(_layouts);
    }

    public bool ConsumeReloadRequest()
    {
        if (_reloadRequested)
        {
            _reloadRequested = false;
            return true;
        }

        return false;
    }

    public bool ConsumeExitRequest()
    {
        if (_exitRequested)
        {
            _exitRequested = false;
            return true;
        }

        return false;
    }

    private void CreateChapter()
    {
        int nextId = _layouts.Count == 0 ? 1 : _layouts[^1].Id + 1;
        ChapterLayout layout = new()
        {
            Id = nextId,
            Title = GetNextTitle(),
            Zone = ZoneId.DormantMorning,
            Spawn = new Vector2(140f, Current.Spawn.Y),
            Checkpoint = new Vector2(140f, Current.Spawn.Y),
            Goal = new Vector2(1400f, Current.Spawn.Y),
            Door = Current.Door,
            Switch = Current.Switch,
            RollingRock = false,
            ShaderId = ShaderLibrary.GetDefaultForZone(ZoneId.DormantMorning),
            SpawnSize = Current.SpawnSize,
            GoalSize = Current.GoalSize,
            CheckpointSize = Current.CheckpointSize
        };
        layout.Platforms.Add(new PlatformData { Bounds = new Rectangle(-600, (int)Current.Spawn.Y + 54, 6200, 400), Rotation = 0f });
        _layouts.Add(layout);
        _currentIndex = _layouts.Count - 1;
        _reloadRequested = true;
        MarkDirty();
    }

    private void DeleteCurrentChapter()
    {
        if (_layouts.Count <= 1)
        {
            return;
        }

        _layouts.RemoveAt(_currentIndex);
        ReindexLayouts();
        _currentIndex = Math.Clamp(_currentIndex, 0, _layouts.Count - 1);
        _reloadRequested = true;
        MarkDirty();
    }

    private void DeleteChapterAt(int index)
    {
        if (_layouts.Count <= 1)
        {
            return;
        }

        if (index < 0 || index >= _layouts.Count)
        {
            return;
        }

        _layouts.RemoveAt(index);
        ReindexLayouts();
        _currentIndex = Math.Clamp(_currentIndex, 0, _layouts.Count - 1);
        _chapterMenuIndex = Math.Clamp(_chapterMenuIndex, 0, _layouts.Count - 1);
        _reloadRequested = true;
        MarkDirty();
    }

    private void ReindexLayouts()
    {
        for (int i = 0; i < _layouts.Count; i++)
        {
            _layouts[i].Id = i + 1;
        }

        _nameIndex = _layouts.Count;
    }

    private static string GetNameByIndex(int index)
    {
        if (NamePool.Length == 0)
        {
            return "CUSTOM";
        }

        return NamePool[Math.Abs(index) % NamePool.Length];
    }

    private string GetNextTitle()
    {
        string title = GetNameByIndex(_nameIndex);
        _nameIndex++;
        return title;
    }

    private void PlaceAt(Vector2 world)
    {
        ChapterLayout layout = Current;
        Rectangle rect = new((int)world.X - 40, (int)world.Y - 10, 80, 20);

        switch (_tool)
        {
            case Tool.Platform:
                layout.Platforms.Add(new PlatformData { Bounds = rect, Rotation = 0f });
                break;
            case Tool.Hazard:
                layout.Hazards.Add(new HazardData { Bounds = new Rectangle(rect.X, rect.Y + 10, 80, 10), Rotation = 0f });
                break;
            case Tool.Spike:
                layout.Spikes.Add(new SpikeTrapData
                {
                    Bounds = new Rectangle(rect.X, rect.Y + 4, 60, 16),
                    CycleSeconds = 2.4f,
                    ActiveSeconds = 0.9f,
                    OffsetSeconds = 0.2f,
                    Rotation = 0f
                });
                break;
            case Tool.LaserGate:
                layout.LaserGates.Add(new LaserGateData
                {
                    Bounds = new Rectangle(rect.X + 20, rect.Y - 80, 20, 120),
                    CycleSeconds = 2.8f,
                    ActiveSeconds = 1.1f,
                    OffsetSeconds = 0.4f,
                    Rotation = 0f
                });
                break;
            case Tool.MovingPlatformH:
            case Tool.MovingPlatformV:
                layout.MovingPlatforms.Add(new MovingPlatformData
                {
                    Bounds = new Rectangle(rect.X, rect.Y, 120, 16),
                    Amplitude = 80f,
                    Speed = 1.1f,
                    Rotation = 0f,
                    Vertical = _tool == Tool.MovingPlatformV
                });
                break;
            case Tool.Door:
                layout.Door = new Rectangle(rect.X, rect.Y - 120, 60, 200);
                break;
            case Tool.Switch:
                layout.Switch = new Rectangle(rect.X, rect.Y + 10, 36, 36);
                break;
            case Tool.SteamEmitter:
                layout.SteamEmitters.Add(new SteamEmitterData
                {
                    Bounds = new Rectangle(rect.X, rect.Y - 20, 80, 40),
                    Intensity = 1f,
                    Rotation = 0f
                });
                break;
        }
    }

    private void RemoveNearest(Vector2 world)
    {
        ChapterLayout layout = Current;
        float best = 80f;
        int index = -1;

        for (int i = 0; i < layout.Platforms.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.Platforms[i].Bounds.Center.X, layout.Platforms[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.Platforms.RemoveAt(index);
            return;
        }

        for (int i = 0; i < layout.Hazards.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.Hazards[i].Bounds.Center.X, layout.Hazards[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.Hazards.RemoveAt(index);
            return;
        }

        for (int i = 0; i < layout.Spikes.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.Spikes[i].Bounds.Center.X, layout.Spikes[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.Spikes.RemoveAt(index);
            return;
        }

        for (int i = 0; i < layout.MovingPlatforms.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.MovingPlatforms[i].Bounds.Center.X, layout.MovingPlatforms[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.MovingPlatforms.RemoveAt(index);
            return;
        }

        for (int i = 0; i < layout.LaserGates.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.LaserGates[i].Bounds.Center.X, layout.LaserGates[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.LaserGates.RemoveAt(index);
            return;
        }

        for (int i = 0; i < layout.SteamEmitters.Count; i++)
        {
            float dist = Vector2.Distance(new Vector2(layout.SteamEmitters[i].Bounds.Center.X, layout.SteamEmitters[i].Bounds.Center.Y), world);
            if (dist < best)
            {
                best = dist;
                index = i;
            }
        }
        if (index >= 0)
        {
            layout.SteamEmitters.RemoveAt(index);
        }
    }

    private static void DrawRotatedRect(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, float rotation, Color color)
    {
        Vector2 origin = new(rect.Width * 0.5f, rect.Height * 0.5f);
        Vector2 position = new(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);
        spriteBatch.Draw(pixel, position, null, color, rotation, origin, new Vector2(rect.Width, rect.Height), SpriteEffects.None, 0f);
    }

    public void DrawHighlight(SpriteBatch spriteBatch, Texture2D pixel, Matrix cameraTransform, ZonePalette palette, Point mouse, Viewport viewport)
    {
        if (IsPointInMenu(mouse, viewport, _menuMode, _menuWidth, _menuScroll))
        {
            return;
        }

        DrawMovingPlatformPaths(spriteBatch, pixel, palette);
        DrawSelection(spriteBatch, pixel, palette);

        if (TryGetHovered(mouse, cameraTransform, out OverlayElement hover))
        {
            Rectangle rect = hover.Bounds;
            Rectangle outline = new(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4);
            spriteBatch.Draw(pixel, outline, palette.Light * 0.35f);
        }

        if (_isSelecting && _selectionWorldRect.Width > 0 && _selectionWorldRect.Height > 0)
        {
            DrawOutline(spriteBatch, pixel, _selectionWorldRect, palette.Light * 0.2f, 2);
        }

        DrawPlacementPreview(spriteBatch, pixel, palette, mouse, cameraTransform);
    }

    private void HandleMenu(InputState input, float deltaSeconds, Viewport viewport, Matrix cameraTransform)
    {
        MenuLayout layout = new(viewport, _menuMode, _menuWidth, _menuScroll);
        Point mouse = input.MousePosition;

        if (_menuMode != MenuMode.Minimized)
        {
            bool onResizeEdge = IsOnResizeEdge(mouse, viewport, _menuMode, _menuWidth);
            if (input.IsNewLeftClick && onResizeEdge)
            {
                _isResizingMenu = true;
                _resizeStartX = mouse.X;
                _resizeStartWidth = _menuWidth;
                return;
            }
            if (_isResizingMenu && input.IsLeftDown)
            {
                int delta = mouse.X - _resizeStartX;
                _menuWidth = Math.Clamp(_resizeStartWidth + delta, 200, GetMaxMenuWidth(viewport));
                return;
            }
            if (_isResizingMenu && !input.IsLeftDown)
            {
                _isResizingMenu = false;
            }
        }

        if (input.IsNewLeftClick)
        {
            if (layout.ButtonClicked(mouse, MenuAction.ToggleMenu))
            {
                _menuMode = _menuMode == MenuMode.Minimized ? MenuMode.Normal : MenuMode.Minimized;
                return;
            }

            if (_menuMode == MenuMode.Minimized)
            {
                return;
            }

            if (layout.ButtonClicked(mouse, MenuAction.ToggleFull))
            {
                _menuMode = _menuMode == MenuMode.Full ? MenuMode.Normal : MenuMode.Full;
                _menuWidth = _menuMode == MenuMode.Full ? GetMaxMenuWidth(viewport) : Math.Min(_menuWidth, GetMaxMenuWidth(viewport));
                return;
            }

            if (layout.ButtonClicked(mouse, MenuAction.ToolPlatform)) _tool = Tool.Platform;
            if (layout.ButtonClicked(mouse, MenuAction.ToolHazard)) _tool = Tool.Hazard;
            if (layout.ButtonClicked(mouse, MenuAction.ToolSpike)) _tool = Tool.Spike;
            if (layout.ButtonClicked(mouse, MenuAction.ToolLaser)) _tool = Tool.LaserGate;
            if (layout.ButtonClicked(mouse, MenuAction.ToolMovingPlatformH)) _tool = Tool.MovingPlatformH;
            if (layout.ButtonClicked(mouse, MenuAction.ToolMovingPlatformV)) _tool = Tool.MovingPlatformV;
            if (layout.ButtonClicked(mouse, MenuAction.ToolDoor)) _tool = Tool.Door;
            if (layout.ButtonClicked(mouse, MenuAction.ToolSwitch)) _tool = Tool.Switch;
            if (layout.ButtonClicked(mouse, MenuAction.ToolSteamEmitter)) _tool = Tool.SteamEmitter;

            if (layout.ButtonClicked(mouse, MenuAction.ChapterMenu))
            {
                _chapterMenuOpen = true;
                _chapterMenuIndex = _currentIndex;
            }
            if (layout.ButtonClicked(mouse, MenuAction.BrightnessDown)) Current.Brightness = MathHelper.Clamp(Current.Brightness - 0.05f, 0f, 1f);
            if (layout.ButtonClicked(mouse, MenuAction.BrightnessUp)) Current.Brightness = MathHelper.Clamp(Current.Brightness + 0.05f, 0f, 1f);
            if (layout.ButtonClicked(mouse, MenuAction.ShaderPrev)) Current.ShaderId = WrapShader(Current.ShaderId - 1);
            if (layout.ButtonClicked(mouse, MenuAction.ShaderNext)) Current.ShaderId = WrapShader(Current.ShaderId + 1);
            if (layout.ButtonClicked(mouse, MenuAction.TooltipsToggle)) _tooltipsEnabled = !_tooltipsEnabled;
            if (layout.ButtonClicked(mouse, MenuAction.Exit))
            {
                _exitRequested = true;
                Save();
            }
        }

        if (_chapterMenuOpen && input.IsNewLeftClick)
        {
            HandleChapterMenuClick(input.MousePosition, viewport);
        }

        if (input.IsLeftDown && _menuMode != MenuMode.Minimized)
        {
            Vector2 pan = Vector2.Zero;
            if (layout.ButtonHeld(mouse, MenuAction.PanLeft)) pan.X -= 1f;
            if (layout.ButtonHeld(mouse, MenuAction.PanRight)) pan.X += 1f;
            if (layout.ButtonHeld(mouse, MenuAction.PanUp)) pan.Y -= 1f;
            if (layout.ButtonHeld(mouse, MenuAction.PanDown)) pan.Y += 1f;
            _cameraTarget += pan * 380f * deltaSeconds;
        }
    }

    private void AdjustMenuScroll(int scrollDelta, Viewport viewport)
    {
        if (_menuMode == MenuMode.Minimized)
        {
            return;
        }

        MenuLayout layout = new(viewport, _menuMode, _menuWidth, 0);
        int maxScroll = Math.Max(0, layout.ContentHeight - viewport.Height + 40);
        int step = Math.Sign(scrollDelta) * 24;
        _menuScroll = Math.Clamp(_menuScroll - step, 0, maxScroll);
    }

    private void HandleSelectionAndPlacement(InputState input, Viewport viewport, Matrix cameraTransform)
    {
        if (IsPointInMenu(input.MousePosition, viewport, _menuMode, _menuWidth, _menuScroll))
        {
            return;
        }

        Point mouse = input.MousePosition;

        if (input.IsNewRightClick)
        {
            if (TryGetHovered(mouse, cameraTransform, out OverlayElement hover))
            {
                bool isSameSingle = _selection.Count == 1
                    && ElementsEqual(_selection[0], hover);

                _selection.Clear();
                if (!isSameSingle)
                {
                    _selection.Add(hover);
                }

                _isSelecting = false;
                _selectionWorldRect = Rectangle.Empty;
                return;
            }

            _isSelecting = true;
            _selectStart = mouse;
            _selectionWorldRect = Rectangle.Empty;
        }

        if (_isSelecting && input.IsRightDown)
        {
            UpdateSelectionRect(mouse, cameraTransform);
        }

        if (_isSelecting && !input.IsRightDown)
        {
            int dx = Math.Abs(mouse.X - _selectStart.X);
            int dy = Math.Abs(mouse.Y - _selectStart.Y);
            if (dx > 6 || dy > 6)
            {
                SelectInRect(_selectionWorldRect);
            }

            _isSelecting = false;
            _selectionWorldRect = Rectangle.Empty;
        }

        if (input.IsNewLeftClick)
        {
            Vector2 world = ScreenToWorld(mouse.ToVector2(), cameraTransform);
            PlaceAt(world);
            MarkDirty();
        }
    }

    private void HandleSelectionMovement(InputState input, float deltaSeconds)
    {
        if (_selection.Count == 0 || _isSelecting)
        {
            return;
        }

        if (input.IsNewKeyPress(Microsoft.Xna.Framework.Input.Keys.Escape))
        {
            _selection.Clear();
            return;
        }

        Vector2 direction = Vector2.Zero;
        if (input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.A)) direction.X -= 1f;
        if (input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.D)) direction.X += 1f;
        if (input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.W)) direction.Y -= 1f;
        if (input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.S)) direction.Y += 1f;

        if (direction == Vector2.Zero)
        {
            return;
        }

        if (direction.LengthSquared() > 1f)
        {
            direction.Normalize();
        }

        Vector2 delta = direction * (SelectionMoveSpeed * deltaSeconds);
        MoveSelection(delta);
        MarkDirty();
    }

    private void MoveSelection(Vector2 delta)
    {
        ChapterLayout layout = Current;
        for (int i = 0; i < _selection.Count; i++)
        {
            OverlayElement item = _selection[i];
            Rectangle moved = OffsetRect(item.Bounds, delta);
            SetElementBounds(layout, item, moved);
            _selection[i] = item with { Bounds = moved };
        }
    }

    private static Rectangle OffsetRect(Rectangle rect, Vector2 delta)
    {
        return new Rectangle(
            rect.X + (int)MathF.Round(delta.X),
            rect.Y + (int)MathF.Round(delta.Y),
            rect.Width,
            rect.Height);
    }

    private void UpdateSelectionRect(Point current, Matrix cameraTransform)
    {
        Vector2 startWorld = ScreenToWorld(_selectStart.ToVector2(), cameraTransform);
        Vector2 currentWorld = ScreenToWorld(current.ToVector2(), cameraTransform);
        int left = (int)MathF.Min(startWorld.X, currentWorld.X);
        int right = (int)MathF.Max(startWorld.X, currentWorld.X);
        int top = (int)MathF.Min(startWorld.Y, currentWorld.Y);
        int bottom = (int)MathF.Max(startWorld.Y, currentWorld.Y);
        _selectionWorldRect = new Rectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }

    private void SelectInRect(Rectangle rect)
    {
        _selection.Clear();
        foreach (OverlayElement element in EnumerateOverlayElements(Current))
        {
            if (rect.Intersects(element.Bounds))
            {
                _selection.Add(element);
            }
        }
    }

    private void RemoveSelected()
    {
        if (_selection.Count == 0)
        {
            return;
        }

        ChapterLayout layout = Current;
        foreach (OverlayElement element in _selection)
        {
            RemoveElement(layout, element);
        }

        _selection.Clear();
        MarkDirty();
    }

    private bool RemoveHovered(InputState input, Matrix cameraTransform)
    {
        if (!TryGetHovered(input.MousePosition, cameraTransform, out OverlayElement hover))
        {
            return false;
        }

        ChapterLayout layout = Current;
        if (RemoveElement(layout, hover))
        {
            MarkDirty();
            return true;
        }

        return false;
    }

    private bool TryGetHovered(Point mouse, Matrix cameraTransform, out OverlayElement item)
    {
        Vector2 world = ScreenToWorld(mouse.ToVector2(), cameraTransform);
        foreach (OverlayElement element in EnumerateOverlayElements(Current))
        {
            if (element.Bounds.Contains(world))
            {
                item = element;
                return true;
            }
        }

        item = default;
        return false;
    }

    private void TryAdjustHovered(InputState input, Matrix cameraTransform, int scrollDelta)
    {
        if (!TryGetHovered(input.MousePosition, cameraTransform, out OverlayElement hover))
        {
            return;
        }

        bool adjustRange = (input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftAlt) || input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightAlt))
            && hover.Info.Key == nameof(ChapterLayout.MovingPlatforms)
            && hover.Item is MovingPlatformData;
        if (adjustRange)
        {
            MovingPlatformData data = (MovingPlatformData)hover.Item!;
            float delta = MathF.Sign(scrollDelta) * 10f;
            data.Amplitude = MathHelper.Clamp(data.Amplitude + delta, 20f, 300f);
            return;
        }

        bool rotate = input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift)
            || input.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
        if (rotate)
        {
            float rotDelta = MathF.Sign(scrollDelta) * 0.08f;
            if (TryGetElementRotation(Current, hover, out float rotation))
            {
                SetElementRotation(Current, hover, rotation + rotDelta);
            }
            return;
        }

        float scale = 1f + MathF.Sign(scrollDelta) * 0.05f;
        Rectangle resized = ScaleRect(hover.Bounds, scale);
        SetElementBounds(Current, hover, resized);
        UpdateSelectionBounds(hover, resized);
    }

    private void DrawSelection(SpriteBatch spriteBatch, Texture2D pixel, ZonePalette palette)
    {
        if (_selection.Count == 0)
        {
            return;
        }

        foreach (OverlayElement item in _selection)
        {
            if (item.Bounds != Rectangle.Empty)
            {
                DrawOutline(spriteBatch, pixel, item.Bounds, palette.Accent * 0.35f, 2);
            }
        }
    }

    private static void DrawOutline(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, Color color, int thickness)
    {
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }

    private void DrawPlacementPreview(SpriteBatch spriteBatch, Texture2D pixel, ZonePalette palette, Point mouse, Matrix cameraTransform)
    {
        if (_isSelecting)
        {
            return;
        }

        Vector2 world = ScreenToWorld(mouse.ToVector2(), cameraTransform);
        Rectangle rect = new((int)world.X - 40, (int)world.Y - 10, 80, 20);
        Color tint = palette.Light * 0.25f;

        switch (_tool)
        {
            case Tool.Platform:
                spriteBatch.Draw(pixel, rect, tint);
                break;
            case Tool.Hazard:
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y + 10, 80, 10), palette.Accent * 0.35f);
                break;
            case Tool.Spike:
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y + 4, 60, 16), palette.Accent * 0.35f);
                break;
            case Tool.LaserGate:
                spriteBatch.Draw(pixel, new Rectangle(rect.X + 20, rect.Y - 80, 20, 120), palette.Accent * 0.3f);
                break;
            case Tool.MovingPlatformH:
            case Tool.MovingPlatformV:
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 120, 16), tint);
                break;
            case Tool.Door:
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y - 120, 60, 200), palette.Accent * 0.2f);
                break;
            case Tool.Switch:
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y + 10, 36, 36), palette.Accent * 0.3f);
                break;
            case Tool.SteamEmitter:
                Rectangle emitter = new(rect.X, rect.Y - 20, 80, 40);
                spriteBatch.Draw(pixel, emitter, palette.Accent * 0.25f);
                DrawOutline(spriteBatch, pixel, emitter, palette.Light * 0.25f, 2);
                break;
        }
    }

    private static Rectangle ScaleRect(Rectangle rect, float scale)
    {
        Vector2 center = new(rect.Center.X, rect.Center.Y);
        int width = Math.Clamp((int)(rect.Width * scale), 20, 600);
        int height = Math.Clamp((int)(rect.Height * scale), 10, 400);
        return new Rectangle((int)(center.X - width * 0.5f), (int)(center.Y - height * 0.5f), width, height);
    }

    private static int WrapShader(int shaderId)
    {
        int count = ShaderLibrary.Count;
        if (count <= 0)
        {
            return 0;
        }

        int wrapped = shaderId % count;
        if (wrapped < 0)
        {
            wrapped += count;
        }

        return wrapped;
    }

    private string GetToolTipText()
    {
        return _tool switch
        {
            Tool.Platform => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.MovingPlatformH => "SCROLL SIZE  ALT+SCROLL RANGE  SHIFT+SCROLL ROTATE",
            Tool.MovingPlatformV => "SCROLL SIZE  ALT+SCROLL RANGE  SHIFT+SCROLL ROTATE",
            Tool.Hazard => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.Spike => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.LaserGate => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.SteamEmitter => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.Door => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            Tool.Switch => "SCROLL RESIZE  SHIFT+SCROLL ROTATE",
            _ => string.Empty
        };
    }

    private void DrawMovingPlatformPaths(SpriteBatch spriteBatch, Texture2D pixel, ZonePalette palette)
    {
        foreach (MovingPlatformData platform in Current.MovingPlatforms)
        {
            Rectangle bounds = platform.Bounds;
            int lineThickness = 4;
            int span = (int)MathF.Round(platform.Amplitude * 2f);

            if (platform.Vertical)
            {
                int x = bounds.Center.X - lineThickness / 2;
                int y = bounds.Center.Y - span / 2;
                Rectangle line = new(x, y, lineThickness, span);
                spriteBatch.Draw(pixel, line, palette.Light * 0.25f);
            }
            else
            {
                int x = bounds.Center.X - span / 2;
                int y = bounds.Center.Y - lineThickness / 2;
                Rectangle line = new(x, y, span, lineThickness);
                spriteBatch.Draw(pixel, line, palette.Light * 0.25f);
            }
        }
    }

    private static void AutoPlaceCheckpoint(ChapterLayout layout)
    {
        layout.Checkpoint = new Vector2(layout.Goal.X, layout.Goal.Y);
        if (layout.CheckpointSize.X <= 0f || layout.CheckpointSize.Y <= 0f)
        {
            layout.CheckpointSize = new Vector2(28f, 54f);
        }
        layout.CheckpointRotation = 0f;
    }

    private static void AutoPlaceSpawnAndGoal(ChapterLayout layout)
    {
        if (layout.Platforms.Count == 0)
        {
            return;
        }

        float minX = float.MaxValue;
        float maxRight = float.MinValue;
        float maxY = float.MinValue;
        foreach (PlatformData platform in layout.Platforms)
        {
            Rectangle bounds = platform.Bounds;
            minX = MathF.Min(minX, bounds.Left);
            maxRight = MathF.Max(maxRight, bounds.Right);
            maxY = MathF.Max(maxY, bounds.Bottom);
        }

        float groundY = maxY;
        float spawnX = minX + 120f;
        float goalX = maxRight - 120f;
        if (goalX < spawnX + 80f)
        {
            goalX = spawnX + 80f;
        }

        layout.Spawn = new Vector2(spawnX, groundY - 54f);
        layout.Goal = new Vector2(goalX, groundY - 54f);
        layout.RollingRock = false;
    }

    private void DrawChapterMenu(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport)
    {
        ChapterMenuLayout layout = new(viewport, _layouts.Count, _chapterMenuIndex);
        spriteBatch.Draw(pixel, layout.Panel, palette.Background * 0.9f);

        string header = "CHAPTERS";
        font.DrawString(spriteBatch, pixel, header, new Vector2(layout.Panel.X + 16, layout.Panel.Y + 16), palette.Light, 2.2f, 1, 2);

        for (int i = 0; i < layout.VisibleChapters.Count; i++)
        {
            ChapterRow row = layout.VisibleChapters[i];
            bool active = row.Index == _chapterMenuIndex;
            Color baseColor = active ? palette.Accent * 0.9f : palette.Foreground * 0.6f;
            spriteBatch.Draw(pixel, row.Bounds, baseColor);
            string label = $"CH {row.Index + 1}: {_layouts[row.Index].Title}";
            font.DrawString(spriteBatch, pixel, label, new Vector2(row.Bounds.X + 8, row.Bounds.Y + 6), palette.Light, 1.6f, 1, 2);
        }

        DrawButton(spriteBatch, pixel, font, palette, layout.AddButton, "ADD", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.DeleteButton, "DELETE", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.ExportCodeButton, "EXPORT CODE", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.CloseButton, "CLOSE", false);
    }

    private void HandleChapterMenuClick(Point mouse, Viewport viewport)
    {
        ChapterMenuLayout layout = new(viewport, _layouts.Count, _chapterMenuIndex);

        foreach (ChapterRow row in layout.VisibleChapters)
        {
            if (row.Bounds.Contains(mouse))
            {
                _chapterMenuIndex = row.Index;
                _currentIndex = row.Index;
                return;
            }
        }

        if (layout.AddButton.Contains(mouse))
        {
            CreateChapter();
            _chapterMenuIndex = _layouts.Count - 1;
            _currentIndex = _chapterMenuIndex;
            return;
        }

        if (layout.DeleteButton.Contains(mouse))
        {
            DeleteChapterAt(_chapterMenuIndex);
            return;
        }

        if (layout.ExportCodeButton.Contains(mouse))
        {
            ExportCode();
            return;
        }

        if (layout.CloseButton.Contains(mouse))
        {
            _chapterMenuOpen = false;
            Save();
        }
    }

    private readonly struct ChapterRow
    {
        public int Index { get; }
        public Rectangle Bounds { get; }

        public ChapterRow(int index, Rectangle bounds)
        {
            Index = index;
            Bounds = bounds;
        }
    }

    private readonly struct ChapterMenuLayout
    {
        public Rectangle Panel { get; }
        public List<ChapterRow> VisibleChapters { get; }
        public Rectangle AddButton { get; }
        public Rectangle DeleteButton { get; }
        public Rectangle ExportCodeButton { get; }
        public Rectangle CloseButton { get; }

        public ChapterMenuLayout(Viewport viewport, int chapterCount, int selectedIndex)
        {
            int panelWidth = Math.Min(420, viewport.Width - 40);
            int panelHeight = Math.Min(520, viewport.Height - 120);
            int panelX = (viewport.Width - panelWidth) / 2;
            int panelY = (viewport.Height - panelHeight) / 2;
            Panel = new Rectangle(panelX, panelY, panelWidth, panelHeight);

            VisibleChapters = new List<ChapterRow>();
            int listTop = panelY + 60;
            int listHeight = panelHeight - 180;
            int rowHeight = 30;
            int visibleCount = Math.Max(1, listHeight / rowHeight);
            int firstIndex = Math.Clamp(selectedIndex - visibleCount / 2, 0, Math.Max(0, chapterCount - visibleCount));
            for (int i = 0; i < visibleCount && firstIndex + i < chapterCount; i++)
            {
                int index = firstIndex + i;
                Rectangle rowRect = new(panelX + 16, listTop + i * rowHeight, panelWidth - 32, rowHeight - 4);
                VisibleChapters.Add(new ChapterRow(index, rowRect));
            }

            int buttonY = panelY + panelHeight - 100;
            int buttonW = (panelWidth - 48) / 2;
            AddButton = new Rectangle(panelX + 16, buttonY, buttonW, 32);
            DeleteButton = new Rectangle(panelX + 32 + buttonW, buttonY, buttonW, 32);
            ExportCodeButton = new Rectangle(panelX + 16, buttonY + 40, panelWidth - 32, 32);
            CloseButton = new Rectangle(panelX + 16, buttonY + 80, panelWidth - 32, 32);
        }
    }

    private static Vector2 ScreenToWorld(Vector2 screen, Matrix cameraTransform)
    {
        Matrix inverse = Matrix.Invert(cameraTransform);
        return Vector2.Transform(screen, inverse);
    }

    private static Rectangle GetMarkerBounds(Vector2 position, Vector2 size)
    {
        float width = size.X <= 0f ? 28f : size.X;
        float height = size.Y <= 0f ? 54f : size.Y;
        return new Rectangle((int)position.X, (int)position.Y, (int)width, (int)height);
    }

    private void UpdateAutoSave(float deltaSeconds)
    {
        _autoSaveTimer += deltaSeconds;
        if (_autoSaveTimer < 3f)
        {
            return;
        }

        _autoSaveTimer = 0f;
        if (_autoSaveDirty)
        {
            Save();
        }
    }

    private void MarkDirty()
    {
        _autoSaveDirty = true;
    }

    private enum Tool
    {
        Platform,
        Hazard,
        Spike,
        LaserGate,
        MovingPlatformH,
        MovingPlatformV,
        Door,
        Switch,
        SteamEmitter
    }

    private void DrawMenu(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport)
    {
        MenuLayout layout = new(viewport, _menuMode, _menuWidth, _menuScroll);
        if (_menuMode != MenuMode.Minimized)
        {
            spriteBatch.Draw(pixel, layout.Panel, palette.Background * 0.75f);
            Rectangle handle = new(layout.Panel.Right - 2, 0, 4, viewport.Height);
            spriteBatch.Draw(pixel, handle, palette.Light * 0.15f);
        }

        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToggleMenu), _menuMode == MenuMode.Minimized ? "OPEN" : "MIN", false);
        if (_menuMode == MenuMode.Minimized)
        {
            return;
        }

        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToggleFull), _menuMode == MenuMode.Full ? "NORMAL" : "FULL", false);

        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolPlatform), "PLATFORM", _tool == Tool.Platform);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolHazard), "HAZARD", _tool == Tool.Hazard);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolSpike), "SPIKE", _tool == Tool.Spike);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolLaser), "LASER", _tool == Tool.LaserGate);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolMovingPlatformH), "HORIZONTAL MOVING PLATFORM", _tool == Tool.MovingPlatformH);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolMovingPlatformV), "VERTICAL MOVING PLATFORM", _tool == Tool.MovingPlatformV);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolDoor), "DOOR", _tool == Tool.Door);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolSwitch), "SWITCH", _tool == Tool.Switch);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ToolSteamEmitter), "STEAM", _tool == Tool.SteamEmitter);

        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ChapterMenu), "CHAPTERS", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.BrightnessDown), "BRI-", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.BrightnessUp), "BRI+", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ShaderPrev), "SHADER-", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.ShaderNext), "SHADER+", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.TooltipsToggle), _tooltipsEnabled ? "TIPS ON" : "TIPS OFF", false);
        DrawButton(spriteBatch, pixel, font, palette, layout.Get(MenuAction.Exit), "EXIT", false);

        // Removed pan buttons (<, >, ^, v) as WASD is used for movement

        string header = $"CREATOR CHAPTER {Current.Id}: {Current.Title}";
        font.DrawString(spriteBatch, pixel, header, new Vector2(layout.Panel.X + 12, layout.Panel.Y + 10), palette.Light, 2f, 1, 2);

        string shaderLabel = $"SHADER: {ShaderLibrary.GetName(Current.ShaderId)}";
        font.DrawString(spriteBatch, pixel, shaderLabel, new Vector2(layout.Panel.X + 12, layout.Panel.Y + 36), palette.Light * 0.8f, 1.6f, 1, 2);

        if (_tooltipsEnabled)
        {
            string hint = GetToolTipText();
            Vector2 hintSize = font.MeasureString(hint, 1.4f);
            float hintX = viewport.Width - hintSize.X - 16f;
            float hintY = 16f;
            font.DrawString(spriteBatch, pixel, hint, new Vector2(hintX, hintY), palette.Light * 0.7f, 1.4f, 1, 2);
        }

        if (_chapterMenuOpen)
        {
            DrawChapterMenu(spriteBatch, pixel, font, palette, viewport);
        }
    }

    private static void DrawButton(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Rectangle rect, string label, bool active)
    {
        Color baseColor = active ? palette.Accent * 0.9f : palette.Foreground * 0.6f;
        spriteBatch.Draw(pixel, rect, baseColor);
        Vector2 size = font.MeasureString(label, 1.8f);
        Vector2 pos = new(rect.X + (rect.Width - size.X) * 0.5f, rect.Y + (rect.Height - size.Y) * 0.5f);
        font.DrawString(spriteBatch, pixel, label, pos, palette.Light, 1.8f, 1, 2);
    }

    private static bool IsPointInMenu(Point point, Viewport viewport, MenuMode mode, int menuWidth, int menuScroll)
    {
        MenuLayout layout = new(viewport, mode, menuWidth, menuScroll);
        if (mode == MenuMode.Minimized)
        {
            return layout.Get(MenuAction.ToggleMenu).Contains(point);
        }

        return layout.Panel.Contains(point)
            || layout.Get(MenuAction.ToggleMenu).Contains(point)
            || IsOnResizeEdge(point, viewport, mode, menuWidth);
    }

    private readonly struct MenuLayout
    {
        public Rectangle Panel { get; }
        public int ContentHeight { get; }
        private readonly Dictionary<MenuAction, Rectangle> _rects;

        public MenuLayout(Viewport viewport, MenuMode mode, int menuWidth, int scrollOffset)
        {
            int panelWidth = mode switch
            {
                MenuMode.Full => Math.Min(GetMaxMenuWidth(viewport), viewport.Width),
                MenuMode.Minimized => 0,
                _ => Math.Clamp(menuWidth, 200, GetMaxMenuWidth(viewport))
            };
            Panel = new Rectangle(0, 0, panelWidth, viewport.Height);
            _rects = new Dictionary<MenuAction, Rectangle>();

            int x = 14;
            int y = 60 - scrollOffset;
            int w = Math.Max(panelWidth - 28, 60);
            int h = 26;

            Add(MenuAction.ToggleMenu, 10, 10, 60, 36);
            if (mode == MenuMode.Minimized)
            {
                ContentHeight = 0;
                return;
            }

            Add(MenuAction.ToggleFull, x, y - 40, w, h);

            Add(MenuAction.ToolPlatform, x, y, w, h); y += 30;
            Add(MenuAction.ToolHazard, x, y, w, h); y += 30;
            Add(MenuAction.ToolSpike, x, y, w, h); y += 30;
            Add(MenuAction.ToolLaser, x, y, w, h); y += 30;
            Add(MenuAction.ToolMovingPlatformH, x, y, w, h); y += 30;
            Add(MenuAction.ToolMovingPlatformV, x, y, w, h); y += 30;
            Add(MenuAction.ToolDoor, x, y, w, h); y += 30;
            Add(MenuAction.ToolSwitch, x, y, w, h); y += 30;
            Add(MenuAction.ToolSteamEmitter, x, y, w, h); y += 30;
            y += 40;

            Add(MenuAction.ChapterMenu, x, y, w, h); y += 30;
            Add(MenuAction.BrightnessDown, x, y, w, h); y += 30;
            Add(MenuAction.BrightnessUp, x, y, w, h); y += 30;
            Add(MenuAction.ShaderPrev, x, y, w, h); y += 30;
            Add(MenuAction.ShaderNext, x, y, w, h); y += 30;
            Add(MenuAction.TooltipsToggle, x, y, w, h); y += 30;
            Add(MenuAction.Exit, x, y, w, h);

            int panY = viewport.Height - 120 - scrollOffset;
            Add(MenuAction.PanLeft, x, panY, 60, 40);
            Add(MenuAction.PanRight, x + 70, panY, 60, 40);
            Add(MenuAction.PanUp, x + 140, panY, 40, 40);
            Add(MenuAction.PanDown, x + 190, panY, 40, 40);

            int maxBottom = 0;
            foreach (Rectangle rect in _rects.Values)
            {
                maxBottom = Math.Max(maxBottom, rect.Bottom + scrollOffset);
            }
            ContentHeight = maxBottom;
        }

        private void Add(MenuAction action, int x, int y, int w, int h)
        {
            _rects[action] = new Rectangle(x, y, w, h);
        }

        public Rectangle Get(MenuAction action) => _rects[action];

        public bool ButtonClicked(Point mouse, MenuAction action)
        {
            return _rects.TryGetValue(action, out Rectangle rect) && rect.Contains(mouse);
        }

        public bool ButtonHeld(Point mouse, MenuAction action)
        {
            return _rects.TryGetValue(action, out Rectangle rect) && rect.Contains(mouse);
        }
    }

    private enum MenuAction
    {
        ToggleMenu,
        ToolPlatform,
        ToolHazard,
        ToolSpike,
        ToolLaser,
        ToolMovingPlatformH,
        ToolMovingPlatformV,
        ToolDoor,
        ToolSwitch,
        ToolSteamEmitter,
        ToggleFull,
        ChapterMenu,
        BrightnessDown,
        BrightnessUp,
        ShaderPrev,
        ShaderNext,
        TooltipsToggle,
        Exit,
        PanLeft,
        PanRight,
        PanUp,
        PanDown
    }
    private enum MenuMode
    {
        Normal,
        Full,
        Minimized
    }

    private static int GetMaxMenuWidth(Viewport viewport)
    {
        return Math.Clamp(viewport.Width - 40, 320, viewport.Width);
    }

    private static bool IsOnResizeEdge(Point point, Viewport viewport, MenuMode mode, int menuWidth)
    {
        if (mode == MenuMode.Minimized)
        {
            return false;
        }

        int width = mode == MenuMode.Full ? viewport.Width : Math.Clamp(menuWidth, 200, GetMaxMenuWidth(viewport));
        int edgeX = width;
        return point.X >= edgeX - 8 && point.X <= edgeX + 4 && point.Y >= 0 && point.Y <= viewport.Height;
    }

    // OverlayElement and helpers provide generic selection/hover handling for all layout items.
}
