#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.Core;
using SteamGame.Gameplay;
using SteamGame.UI;
using SteamGame.Rendering;
using SteamGame.Audio;

namespace SteamGame;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private Player _player = null!;
    private Camera2D _camera = null!;
    private ZoneId _zone = ZoneId.DormantMorning;
    private Level _level = null!;
    private ComplianceScore _compliance = null!;
    private ChapterManager _chapters = null!;
    private ChapterSelectScreen _chapterSelect = null!;
    private CreatorMode _creator = null!;
    private InputState _input = null!;
    private BitmapFont _font = null!;
    private TitleScreen _titleScreen = null!;
    private SettingsScreen _settingsScreen = null!;
    private PauseScreen _pauseScreen = null!;
    private GameSettings _settings = null!;
    private ScreenState _screenState = ScreenState.Title;
    private float _timeSeconds;
    private float _chapterBrightness = 1f;
    private int _chapterShaderId = ShaderLibrary.DefaultId;
    private ParticleSystem _particles = null!;
    private bool _isDying;
    private float _deathTimer;
    private const float DeathFadeSeconds = 0.5f;
    private const float DeathHoldSeconds = 0.4f;
    private AudioEngine _audio = null!;
    private float _steamPassCooldown;
    private bool _wasInSteam;
    private bool _isChapterTransition;
    private float _chapterTransitionTimer;
    private int _pendingChapterIndex = -1;
    private const float ChapterTransitionSeconds = 0.9f;
    private bool _checkpointReached;
    private EndingType _endingType;
    private float _endingTimer;
    private const float EndingFadeInSeconds = 0.8f;
    private const float EndingHoldSeconds = 1.6f;
    private const float EndingFadeOutSeconds = 0.9f;
    private float _mainAutoSaveTimer;
    private const float MainAutoSaveInterval = 3f;
    private readonly List<bool> _laserWasActive = new();
    private float _cameraShakeTimer;
    private float _cameraShakeStrength;
    private const float CameraShakeDuration = 0.35f;
    private const float CameraShakeMax = 10f;
    private readonly Random _random = new();
    private Rectangle _fullscreenRect;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = GameConfig.ScreenWidth;
        _graphics.PreferredBackBufferHeight = GameConfig.ScreenHeight;
        _graphics.ApplyChanges();
        Window.Title = GameConfig.Title;

        LoadShaderDefaults();

        _player = new Player(new Vector2(220f, GameConfig.GroundY - 54f));
        _level = new Level(GameConfig.GroundY);
        _compliance = new ComplianceScore();
        _chapters = new ChapterManager(GameConfig.GroundY);
        _chapterSelect = new ChapterSelectScreen();
        _creator = new CreatorMode(GameConfig.GroundY);
        _camera = new Camera2D();
        _camera.Snap(_player.Center);
        _input = new InputState();
        _settings = new GameSettings();
        _settings.Apply(_graphics);
        _titleScreen = new TitleScreen();
        _settingsScreen = new SettingsScreen();
        _pauseScreen = new PauseScreen();
        _particles = new ParticleSystem();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1, false, SurfaceFormat.Color);
        _pixel.SetData(new[] { Color.White });
        _font = new BitmapFont();
        _audio = new AudioEngine();
    }

    protected override void Update(GameTime gameTime)
    {
        _input.Update();
        float deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _timeSeconds += deltaSeconds;
        _steamPassCooldown = MathF.Max(0f, _steamPassCooldown - deltaSeconds);
        UpdateCameraShake(deltaSeconds);
        _zone = _chapters.Current.Zone;
        _audio?.Update(
            deltaSeconds,
            _zone,
            _compliance.Value,
            _chapterShaderId,
            _settings.MasterVolume,
            _settings.AmbientVolume,
            _settings.MusicVolume,
            _settings.SfxVolume);
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            Exit();
        }

        switch (_screenState)
        {
            case ScreenState.Title:
                _titleScreen.Update(_input, _font, GraphicsDevice.Viewport);
                if (_titleScreen.TryConfirm(_input, _font, GraphicsDevice.Viewport, out int titleSelection))
                {
                    if (titleSelection == 0)
                    {
                        ReloadChaptersFromStorage();
                        _screenState = ScreenState.ChapterSelect;
                    }
                    else if (titleSelection == 1)
                    {
                        _screenState = ScreenState.Settings;
                    }
                    else if (titleSelection == 2)
                    {
                        _camera.Snap(Vector2.Zero);
                        _screenState = ScreenState.Creator;
                    }
                    else
                    {
                        Exit();
                    }
                }
                break;
            case ScreenState.Settings:
                _settingsScreen.Update(_input, _settings, _font, GraphicsDevice.Viewport, (float)gameTime.ElapsedGameTime.TotalSeconds);
                _settings.Apply(_graphics);
                if (_settingsScreen.IsBackPressed(_input, _font, GraphicsDevice.Viewport))
                {
                    _screenState = ScreenState.Title;
                }
                break;
            case ScreenState.ChapterSelect:
                _chapterSelect.Update(_input, _font, GraphicsDevice.Viewport, GetChapterLabels());
                if (_chapterSelect.TryConfirm(_input, _font, GraphicsDevice.Viewport, GetChapterLabels(), out int chapterSelection))
                {
                    _chapters.SetChapter(chapterSelection);
                    ResetGame();
                    _screenState = ScreenState.Gameplay;
                }
                if (_input.IsNewKeyPress(Keys.Escape))
                {
                    _screenState = ScreenState.Title;
                }
                break;
            case ScreenState.Creator:
                _creator.Update(_input, (float)gameTime.ElapsedGameTime.TotalSeconds, GraphicsDevice.Viewport, _camera.GetTransform(GraphicsDevice.Viewport));
                _camera.Update(_creator.CameraTarget, (float)gameTime.ElapsedGameTime.TotalSeconds);
                _level.ConfigureForChapter(new Chapter(_creator.Current.Id, _creator.Current.Title, _creator.Current.Spawn, _creator.Current.Goal, _creator.Current.Zone), _creator.Current);
                _zone = _creator.Current.Zone;
                _chapterBrightness = _creator.Current.Brightness < 0f ? 1f : MathHelper.Clamp(_creator.Current.Brightness, 0f, 1f);
                _chapterShaderId = ShaderLibrary.Get(_creator.Current.ShaderId).Id;
                if (_creator.ConsumeReloadRequest())
                {
                    _chapters = new ChapterManager(GameConfig.GroundY);
                }
                if (_creator.ConsumeExitRequest())
                {
                    _screenState = ScreenState.Title;
                }
                break;
            case ScreenState.Gameplay:
                if (_isChapterTransition)
                {
                    UpdateChapterTransition(deltaSeconds);
                    break;
                }
                if (_input.IsNewKeyPress(Keys.Escape))
                {
                    _screenState = ScreenState.Paused;
                }
                if (!_isDying && _input.IsNewKeyPress(Keys.E) && _level.IsPlayerNearSwitch(_player.Bounds))
                {
                    _level.ToggleDoor(_compliance);
                }
                _level.Update(deltaSeconds, _player.Bounds, _chapters.Current.Id);
                if (!_isDying)
                {
                    float steamSlow = GetSteamSlowMultiplier(_player.Bounds);
                    _player.Update(gameTime, _input, GameConfig.GroundY, _level.GetSolidColliders(), steamSlow);
                    if (_level.IsPlayerInHazard(_player.Bounds))
                    {
                        BeginDeath();
                    }
                    CheckCheckpointAudio();
                }
                else
                {
                    UpdateDeath(deltaSeconds);
                }
                UpdateMainAutoSave(deltaSeconds);
                HandleSteamAudio();
                if (_level.ConsumeRockImpact())
                {
                    TriggerCameraShake(0.8f);
                }
                if (_player.Position.X >= _chapters.Current.Goal.X)
                {
                    int next = _chapters.CurrentIndex + 1;
                    if (next < _chapters.Chapters.Count)
                    {
                        StartChapterTransition(next);
                    }
                    else
                    {
                        BeginEnding();
                    }
                }
                _camera.Update(_player.Center, deltaSeconds);
                break;
            case ScreenState.Ending:
                UpdateEnding(deltaSeconds);
                break;
            case ScreenState.Paused:
                if (_input.IsNewKeyPress(Keys.Escape))
                {
                    _screenState = ScreenState.Gameplay;
                }
                _pauseScreen.Update(_input, _font, GraphicsDevice.Viewport);
                if (_pauseScreen.TryConfirm(_input, _font, GraphicsDevice.Viewport, out int pauseSelection))
                {
                    if (pauseSelection == 0)
                    {
                        _screenState = ScreenState.Gameplay;
                    }
                    else if (pauseSelection == 1)
                    {
                        _screenState = ScreenState.Settings;
                    }
                    else if (pauseSelection == 2)
                    {
                        _screenState = ScreenState.ChapterSelect;
                    }
                    else if (pauseSelection == 3)
                    {
                        RestartRunFromStart();
                    }
                    else
                    {
                        Exit();
                    }
                }
                break;
        }

        if (_screenState == ScreenState.Gameplay || _screenState == ScreenState.Creator || _screenState == ScreenState.Ending)
        {
            UpdateParticles(deltaSeconds);
        }
        else if (_screenState == ScreenState.Title)
        {
            UpdateTitleParticles(deltaSeconds);
        }

        if (_screenState != ScreenState.Gameplay)
        {
            _wasInSteam = false;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        ZonePalette palette = ZonePalettes.Get(_zone);
        ShaderProfile profile = ShaderLibrary.Get(_chapterShaderId);
        Rectangle viewRect = GetViewRect(GraphicsDevice.Viewport);
        GraphicsDevice.Clear(palette.Background);

        if (_screenState == ScreenState.Gameplay || _screenState == ScreenState.Ending)
        {
            _spriteBatch.Begin(transformMatrix: _camera.GetTransform(GraphicsDevice.Viewport));
            DrawEnvironment(palette, profile);
            _level.Draw(_spriteBatch, _pixel, palette, viewRect);
            _particles.Draw(_spriteBatch, _pixel);
            _player.Draw(_spriteBatch, _pixel, Color.Black, palette.Light, _timeSeconds);
            DrawSteamOcclusion(profile);
            _spriteBatch.End();

            _spriteBatch.Begin();
            if (_screenState == ScreenState.Gameplay)
            {
                DrawHud(palette, GraphicsDevice.Viewport);
            }
            DrawShaderOverlay();
            DrawBrightnessOverlay();
            DrawDeathOverlay();
            if (_screenState == ScreenState.Ending)
            {
                DrawEndingOverlay(palette, GraphicsDevice.Viewport);
            }
            _spriteBatch.End();
        }
        else
        {
            _spriteBatch.Begin();
            DrawTitleBackdrop(palette, GraphicsDevice.Viewport);
            if (_screenState == ScreenState.Title)
            {
                _particles.Draw(_spriteBatch, _pixel);
                _titleScreen.Draw(_spriteBatch, _pixel, _font, palette, GraphicsDevice.Viewport);
            }
            else if (_screenState == ScreenState.Paused)
            {
                _pauseScreen.Draw(_spriteBatch, _pixel, _font, palette, GraphicsDevice.Viewport);
            }
            else if (_screenState == ScreenState.ChapterSelect)
            {
                _chapterSelect.Draw(_spriteBatch, _pixel, _font, palette, GraphicsDevice.Viewport, GetChapterLabels());
            }
            else if (_screenState == ScreenState.Creator)
            {
                _spriteBatch.End();
                _spriteBatch.Begin(transformMatrix: _camera.GetTransform(GraphicsDevice.Viewport));
                DrawEnvironment(palette, profile);
                _level.Draw(_spriteBatch, _pixel, palette, viewRect);
                _particles.Draw(_spriteBatch, _pixel);
                _creator.DrawHighlight(_spriteBatch, _pixel, _camera.GetTransform(GraphicsDevice.Viewport), palette, _input.MousePosition, GraphicsDevice.Viewport);
                _spriteBatch.End();
                _spriteBatch.Begin();
                _creator.DrawOverlay(_spriteBatch, _pixel, _font, palette, GraphicsDevice.Viewport);
            }
            else
            {
                _settingsScreen.Draw(_spriteBatch, _pixel, _font, palette, GraphicsDevice.Viewport, _settings);
            }
            DrawShaderOverlay();
            DrawBrightnessOverlay();
            DrawDeathOverlay();
            _spriteBatch.End();
        }

        base.Draw(gameTime);
    }

    private void DrawTitleBackdrop(ZonePalette palette, Viewport viewport)
    {
        Rectangle baseBand = new(0, viewport.Height - 200, viewport.Width, 200);
        _spriteBatch.Draw(_pixel, baseBand, palette.Foreground * 0.85f);

        for (int i = 0; i < 10; i++)
        {
            int x = i * 140 - 60;
            Rectangle tower = new(x, viewport.Height - 380, 52, 260);
            _spriteBatch.Draw(_pixel, tower, palette.Foreground * 0.65f);
            float pulse = 0.04f + 0.02f * MathF.Sin(_timeSeconds * 0.6f + i * 0.5f);
            Rectangle light = new(x - 30, 0, 120, viewport.Height - 200);
            _spriteBatch.Draw(_pixel, light, palette.Light * pulse);
        }

        int fogOffset = (int)(MathF.Sin(_timeSeconds * 0.4f) * 20f);
        Rectangle fog = new(fogOffset, viewport.Height - 260, viewport.Width, 120);
        _spriteBatch.Draw(_pixel, fog, palette.Light * 0.06f);

        Rectangle topFade = new(0, 0, viewport.Width, 160);
        _spriteBatch.Draw(_pixel, topFade, palette.Background * 0.4f);
    }

    private void DrawEnvironment(ZonePalette palette, ShaderProfile profile)
    {
        Rectangle ground = new(-2000, (int)GameConfig.GroundY, 4000, 400);
        _spriteBatch.Draw(_pixel, ground, palette.Foreground * 0.9f);

        DrawBackgroundSilhouettes(palette, profile);

        for (int i = 0; i < 12; i++)
        {
            int x = i * 240 - 600;
            Rectangle column = new(x, (int)GameConfig.GroundY - 260, 64, 260);
            _spriteBatch.Draw(_pixel, column, palette.Foreground * 0.6f);

            float shaftPulse = 0.05f + 0.03f * MathF.Sin(_timeSeconds * 0.8f + i * 0.35f);
            Rectangle lightShaft = new(x - 40, (int)GameConfig.GroundY - 520, 140, 520);
            _spriteBatch.Draw(_pixel, lightShaft, palette.Light * shaftPulse);
        }

        for (int i = 0; i < 6; i++)
        {
            int archX = i * 380 - 520;
            Rectangle archBase = new(archX, (int)GameConfig.GroundY - 140, 220, 18);
            Rectangle archLeft = new(archX, (int)GameConfig.GroundY - 220, 18, 100);
            Rectangle archRight = new(archX + 202, (int)GameConfig.GroundY - 220, 18, 100);
            _spriteBatch.Draw(_pixel, archBase, palette.Foreground * 0.5f);
            _spriteBatch.Draw(_pixel, archLeft, palette.Foreground * 0.5f);
            _spriteBatch.Draw(_pixel, archRight, palette.Foreground * 0.5f);

            Rectangle cable = new(archX - 40, (int)GameConfig.GroundY - 280 + i * 4, 300, 4);
            _spriteBatch.Draw(_pixel, cable, palette.Foreground * 0.35f);
        }

        int fogShift = (int)(MathF.Sin(_timeSeconds * 0.5f) * 40f);
        Rectangle fogBand = new(-2000 + fogShift, (int)GameConfig.GroundY - 120, 4000, 120);
        _spriteBatch.Draw(_pixel, fogBand, palette.Light * 0.05f);
    }

    private void DrawBackgroundSilhouettes(ZonePalette palette, ShaderProfile profile)
    {
        float baseY = GameConfig.GroundY - 360f;
        float parallax = profile.SilhouetteParallaxStrength;
        float drift = _camera.Position.X * parallax;
        for (int i = 0; i < 6; i++)
        {
            float t = _timeSeconds * 0.25f + i;
            float x = -600f + i * 360f + MathF.Sin(t) * 40f + drift * (0.2f + i * 0.03f);
            float y = baseY + MathF.Sin(t * 1.3f) * 18f;
            Rectangle creature = new((int)x, (int)y, 90, 28);
            _spriteBatch.Draw(_pixel, creature, palette.Foreground * 0.45f);

            Rectangle head = new((int)x + 60, (int)y - 10, 26, 18);
            _spriteBatch.Draw(_pixel, head, palette.Foreground * 0.5f);

            Rectangle limb = new((int)x + 16, (int)y + 18, 20, 8);
            _spriteBatch.Draw(_pixel, limb, palette.Foreground * 0.5f);
        }
    }

    private void DrawHud(ZonePalette palette, Viewport viewport)
    {
        string hint = "ESC TO PAUSE   ARROWS MOVE   SPACE JUMP   E INTERACT";
        Vector2 size = _font.MeasureString(hint, 2f);
        Vector2 pos = new((viewport.Width - size.X) * 0.5f, viewport.Height - 40f);
        _font.DrawString(_spriteBatch, _pixel, hint, pos, palette.Light * 0.6f, 2f, 1, 2);

        string compliance = $"COMPLIANCE: {_compliance.Value} ({_compliance.GetStateLabel()})";
        Vector2 complianceSize = _font.MeasureString(compliance, 2f);
        _font.DrawString(_spriteBatch, _pixel, compliance, new Vector2(40f, 24f), palette.Light * 0.75f, 2f, 1, 2);

        string chapter = $"CHAPTER {_chapters.Current.Id}: {_chapters.Current.Title}";
        _font.DrawString(_spriteBatch, _pixel, chapter, new Vector2(40f, 52f), palette.Light * 0.6f, 2f, 1, 2);

        if (_level.IsPlayerNearSwitch(_player.Bounds))
        {
            string prompt = "E TOGGLE SWITCH";
            Vector2 promptSize = _font.MeasureString(prompt, 2f);
            Vector2 promptPos = new((viewport.Width - promptSize.X) * 0.5f, viewport.Height - 80f);
            _font.DrawString(_spriteBatch, _pixel, prompt, promptPos, palette.Accent * 0.8f, 2f, 1, 2);
        }

        if (_chapters.Current.Id == 2 && _level.IsRockActive)
        {
            string warning = "KEEP MOVING - ROCK INBOUND";
            Vector2 warningSize = _font.MeasureString(warning, 2.5f);
            Vector2 warningPos = new((viewport.Width - warningSize.X) * 0.5f, 90f);
            _font.DrawString(_spriteBatch, _pixel, warning, warningPos, palette.Accent * 0.9f, 2.5f, 1, 2);
        }
    }

    private void ResetGame()
    {
        _player = new Player(_chapters.Current.Spawn);
        if (_chapters.TryGetLayout(_chapters.Current.Id, out ChapterLayout layout))
        {
            _level.ConfigureForChapter(_chapters.Current, layout);
            _chapterBrightness = layout.Brightness < 0f ? 1f : MathHelper.Clamp(layout.Brightness, 0f, 1f);
            _chapterShaderId = ShaderLibrary.Get(layout.ShaderId).Id;
        }
        else
        {
            _level.ConfigureForChapter(_chapters.Current);
            _chapterBrightness = 1f;
            _chapterShaderId = ShaderLibrary.DefaultId;
        }
        _level.Reset();
        _compliance = new ComplianceScore();
        _camera.Snap(_player.Center);
        _isDying = false;
        _deathTimer = 0f;
        _wasInSteam = false;
        _steamPassCooldown = 0f;
        _checkpointReached = false;
        _endingTimer = 0f;
        _mainAutoSaveTimer = 0f;
        SyncLaserCache();
    }

    private void RestartRunFromStart()
    {
        ReloadChaptersFromStorage();
        _chapters.SetChapter(0);
        ResetGame();
        _screenState = ScreenState.Gameplay;
    }

    private void ReloadChaptersFromStorage()
    {
        _chapters = new ChapterManager(GameConfig.GroundY);
        _chapterSelect = new ChapterSelectScreen();
    }

    private void UpdateMainAutoSave(float deltaSeconds)
    {
        _mainAutoSaveTimer += deltaSeconds;
        if (_mainAutoSaveTimer < MainAutoSaveInterval)
        {
            return;
        }

        _mainAutoSaveTimer = 0f;
        ChapterStorage.PublishPendingIfAny();
    }

    private void BeginEnding()
    {
        _endingType = DetermineEnding();
        _endingTimer = 0f;
        _screenState = ScreenState.Ending;
        _audio?.TriggerEndingStinger(_endingType);
    }

    private EndingType DetermineEnding()
    {
        bool doorOpen = _level.DoorOpen;
        if (_compliance.Value >= 4 && doorOpen)
        {
            return EndingType.Integration;
        }

        if (_compliance.Value <= -4 || !doorOpen)
        {
            return EndingType.Escape;
        }

        return EndingType.Collapse;
    }

    private void UpdateEnding(float deltaSeconds)
    {
        _endingTimer += deltaSeconds;
        float total = EndingFadeInSeconds + EndingHoldSeconds + EndingFadeOutSeconds;
        if (_endingTimer >= total)
        {
            _screenState = ScreenState.Title;
            ResetGame();
            return;
        }

        if (_input.IsNewKeyPress(Keys.Enter) || _input.IsNewKeyPress(Keys.Space) || _input.IsNewKeyPress(Keys.Escape))
        {
            if (_endingTimer > EndingFadeInSeconds * 0.6f)
            {
                _screenState = ScreenState.Title;
                ResetGame();
            }
        }
    }

    private void ResetToCheckpoint()
    {
        _player = new Player(_level.CheckpointPosition);
        _level.Reset();
        _camera.Snap(_player.Center);
        _isDying = false;
        _deathTimer = 0f;
    }

    private void CheckCheckpointAudio()
    {
        if (_checkpointReached)
        {
            return;
        }

        Vector2 checkpoint = _level.CheckpointPosition;
        Rectangle checkpointRect = new((int)checkpoint.X - 24, (int)checkpoint.Y - 48, 48, 96);
        if (checkpointRect.Intersects(_player.Bounds))
        {
            _checkpointReached = true;
            _audio?.TriggerCheckpointTransition();
        }
    }

    private void BeginDeath()
    {
        _isDying = true;
        _deathTimer = 0f;
    }

    private void UpdateDeath(float deltaSeconds)
    {
        _deathTimer += deltaSeconds;
        if (_deathTimer >= DeathFadeSeconds + DeathHoldSeconds)
        {
            ResetToCheckpoint();
        }
    }

    private void DrawBrightnessOverlay()
    {
        float effectiveBrightness = GetEffectiveBrightness();
        float darkness = 1f - effectiveBrightness;
        if (darkness <= 0f)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, GetFullscreenRect(), Color.Black * (0.65f * darkness));
    }

    private void DrawDeathOverlay()
    {
        if (!_isDying)
        {
            return;
        }

        float t = MathHelper.Clamp(_deathTimer / DeathFadeSeconds, 0f, 1f);
        float alpha = t * 0.85f;
        _spriteBatch.Draw(_pixel, GetFullscreenRect(), Color.Black * alpha);
    }

    private void DrawEndingOverlay(ZonePalette palette, Viewport viewport)
    {
        float total = EndingFadeInSeconds + EndingHoldSeconds + EndingFadeOutSeconds;
        float t = MathHelper.Clamp(_endingTimer / total, 0f, 1f);
        float fadeIn = MathHelper.Clamp(_endingTimer / EndingFadeInSeconds, 0f, 1f);
        float fadeOut = MathHelper.Clamp((_endingTimer - (EndingFadeInSeconds + EndingHoldSeconds)) / EndingFadeOutSeconds, 0f, 1f);
        float alpha = MathHelper.Clamp(fadeIn * (1f - fadeOut), 0f, 1f);

        Color baseColor = _endingType switch
        {
            EndingType.Integration => new Color(200, 230, 255),
            EndingType.Escape => new Color(120, 200, 255),
            EndingType.Collapse => new Color(255, 120, 90),
            _ => palette.Light
        };

        float flash = MathHelper.Clamp(1f - t * 3f, 0f, 1f) * 0.6f;
        _spriteBatch.Draw(_pixel, GetFullscreenRect(), baseColor * (alpha * 0.35f + flash));

        string header = _endingType switch
        {
            EndingType.Integration => "INTEGRATION",
            EndingType.Escape => "ESCAPE",
            EndingType.Collapse => "COLLAPSE",
            _ => "ENDING"
        };
        string sub = _endingType switch
        {
            EndingType.Integration => "COMPLIANCE FULFILLED",
            EndingType.Escape => "SYSTEMS BREACHED",
            EndingType.Collapse => "NETWORK FRACTURED",
            _ => ""
        };

        Vector2 headerSize = _font.MeasureString(header, 4.6f);
        Vector2 headerPos = new((viewport.Width - headerSize.X) * 0.5f, viewport.Height * 0.38f);
        _font.DrawString(_spriteBatch, _pixel, header, headerPos, baseColor * alpha, 4.6f, 2, 3);

        Vector2 subSize = _font.MeasureString(sub, 2.2f);
        Vector2 subPos = new((viewport.Width - subSize.X) * 0.5f, headerPos.Y + 90f);
        _font.DrawString(_spriteBatch, _pixel, sub, subPos, palette.Light * (0.7f * alpha), 2.2f, 1, 2);
    }

    private void DrawShaderOverlay()
    {
        float effectiveBrightness = GetEffectiveBrightness();
        ShaderProfile profile = ShaderLibrary.Get(_chapterShaderId);
        bool alarmActive = _level.HasActiveLaser(_timeSeconds);
        float doorFade = GetDoorFadeAmount();
        float chapterFade = GetChapterFadeAmount();
        ZonePalette palette = ZonePalettes.Get(_zone);
        profile.DrawScreenOverlay(
            _spriteBatch,
            _pixel,
            GraphicsDevice.Viewport,
            _timeSeconds,
            effectiveBrightness,
            _compliance.Value,
            alarmActive,
            doorFade,
            chapterFade,
            palette.Accent);
    }

    private float GetEffectiveBrightness()
    {
        return MathHelper.Clamp(_settings.Brightness * _chapterBrightness, 0f, 1f);
    }

    private void UpdateParticles(float deltaSeconds)
    {
        Viewport viewport = GraphicsDevice.Viewport;
        Rectangle viewRect = GetViewRect(viewport);

        ShaderProfile profile = ShaderLibrary.Get(_chapterShaderId);
        _particles.MaxParticles = ShaderLibrary.GetMaxParticles(_chapterShaderId);
        float brightness = GetEffectiveBrightness();
        float intensity = MathHelper.Clamp(0.5f + brightness * 0.8f, 0.4f, 1.2f);

        _particles.EmitFromArea(profile.AmbientParticles, viewRect, deltaSeconds, intensity);
        foreach (SteamEmitterData emitter in _level.GetSteamEmittersInRect(viewRect))
        {
            if (viewRect.Intersects(emitter.Bounds))
            {
                _particles.EmitFromArea(profile.SteamParticles, emitter.Bounds, deltaSeconds, emitter.Intensity);
            }
        }

        foreach (HazardData hazard in _level.Hazards)
        {
            if (viewRect.Intersects(hazard.Bounds))
            {
                _particles.EmitFromArea(profile.DustParticles, hazard.Bounds, deltaSeconds, 0.6f);
            }
        }

        EnsureLaserCache();
        for (int i = 0; i < _level.LaserGates.Count; i++)
        {
            LaserGate gate = _level.LaserGates[i];
            bool active = gate.IsActive(_timeSeconds);
            if (active && !_laserWasActive[i])
            {
                _particles.EmitFromArea(profile.SparkParticles, gate.Bounds, deltaSeconds, 1.5f);
            }
            _laserWasActive[i] = active;
        }
        _particles.Update(deltaSeconds, GameConfig.GroundY);
    }

    private void UpdateTitleParticles(float deltaSeconds)
    {
        Viewport viewport = GraphicsDevice.Viewport;
        Rectangle viewRect = new(0, 0, viewport.Width, viewport.Height);
        int shaderId = ShaderLibrary.GetDefaultForZone(_zone);
        ShaderProfile profile = ShaderLibrary.Get(shaderId);
        _particles.MaxParticles = ShaderLibrary.GetMaxParticles(shaderId);
        _particles.EmitFromArea(profile.AmbientParticles, viewRect, deltaSeconds, 0.5f);
        _particles.Update(deltaSeconds, GameConfig.GroundY);
    }

    private void EnsureLaserCache()
    {
        int count = _level.LaserGates.Count;
        if (_laserWasActive.Count != count)
        {
            if (_laserWasActive.Count > count)
            {
                _laserWasActive.RemoveRange(count, _laserWasActive.Count - count);
            }
            else
            {
                while (_laserWasActive.Count < count)
                {
                    _laserWasActive.Add(false);
                }
            }
        }
    }

    private void SyncLaserCache()
    {
        EnsureLaserCache();
        for (int i = 0; i < _level.LaserGates.Count; i++)
        {
            _laserWasActive[i] = _level.LaserGates[i].IsActive(_timeSeconds);
        }
    }

    private Rectangle GetViewRect(Viewport viewport)
    {
        float halfWidth = viewport.Width * 0.5f;
        float halfHeight = viewport.Height * 0.5f;
        return new Rectangle(
            (int)(_camera.Position.X - halfWidth - 120f),
            (int)(_camera.Position.Y - halfHeight - 120f),
            (int)(viewport.Width + 240f),
            (int)(viewport.Height + 240f));
    }

    private float GetSteamIntensityAtPlayer(Rectangle playerBounds)
    {
        float intensity = 0f;
        foreach (SteamEmitterData emitter in _level.SteamEmitters)
        {
            if (emitter.Bounds.Intersects(playerBounds))
            {
                intensity = MathF.Max(intensity, emitter.Intensity);
            }
        }

        return intensity;
    }

    private float GetSteamSlowMultiplier(Rectangle playerBounds)
    {
        float intensity = GetSteamIntensityAtPlayer(playerBounds);
        if (intensity <= 0f)
        {
            return 1f;
        }

        float slow = MathHelper.Clamp(intensity * 0.25f, 0f, 0.4f);
        return 1f - slow;
    }

    private void HandleSteamAudio()
    {
        bool inSteam = _level.IsPlayerInSteam(_player.Bounds);
        if (inSteam && !_wasInSteam && _steamPassCooldown <= 0f)
        {
            float intensity = GetSteamIntensityAtPlayer(_player.Bounds);
            float volume = MathHelper.Clamp(0.2f + intensity * 0.2f, 0.08f, 0.5f);
            float frequency = 860f + intensity * 320f;
            _audio?.PlaySfx(WaveformType.Sine, frequency, 0.08f, volume);
            _steamPassCooldown = 0.25f;
        }

        _wasInSteam = inSteam;
    }

    private void DrawSteamOcclusion(ShaderProfile profile)
    {
        float intensity = GetSteamIntensityAtPlayer(_player.Bounds);
        if (intensity <= 0f)
        {
            return;
        }

        ZonePalette palette = ZonePalettes.Get(_zone);
        Rectangle bounds = _player.Bounds;
        bounds.Inflate(6, 6);
        float alpha = MathHelper.Clamp(profile.SteamOcclusionStrength * (0.25f + intensity * 0.35f), 0f, 0.6f);
        _spriteBatch.Draw(_pixel, bounds, palette.Light * alpha);
    }

    private void StartChapterTransition(int nextIndex)
    {
        _isChapterTransition = true;
        _chapterTransitionTimer = 0f;
        _pendingChapterIndex = nextIndex;
    }

    private void UpdateChapterTransition(float deltaSeconds)
    {
        _chapterTransitionTimer += deltaSeconds;
        if (_chapterTransitionTimer >= ChapterTransitionSeconds)
        {
            _isChapterTransition = false;
            _chapterTransitionTimer = 0f;
            if (_pendingChapterIndex >= 0)
            {
                _chapters.SetChapter(_pendingChapterIndex);
                ResetGame();
            }
            _pendingChapterIndex = -1;
        }
        else
        {
            _camera.Update(_player.Center, deltaSeconds);
        }
    }

    private float GetChapterFadeAmount()
    {
        if (!_isChapterTransition)
        {
            return 0f;
        }

        float t = MathHelper.Clamp(_chapterTransitionTimer / ChapterTransitionSeconds, 0f, 1f);
        return MathF.Sin(t * MathF.PI);
    }

    private float GetDoorFadeAmount()
    {
        if (_screenState != ScreenState.Gameplay)
        {
            return 0f;
        }

        Rectangle door = _level.DoorBounds;
        if (door == Rectangle.Empty)
        {
            return 0f;
        }

        Vector2 center = _player.Center;
        float dx = MathF.Max(door.Left - center.X, 0f);
        dx = MathF.Max(dx, center.X - door.Right);
        float dy = MathF.Max(door.Top - center.Y, 0f);
        dy = MathF.Max(dy, center.Y - door.Bottom);
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        float fade = MathHelper.Clamp(1f - distance / 140f, 0f, 1f);
        return fade;
    }

    private void TriggerCameraShake(float intensity)
    {
        _cameraShakeTimer = CameraShakeDuration;
        _cameraShakeStrength = CameraShakeMax * MathHelper.Clamp(intensity, 0f, 1f);
    }

    private void UpdateCameraShake(float deltaSeconds)
    {
        if (_cameraShakeTimer > 0f)
        {
            _cameraShakeTimer = MathF.Max(0f, _cameraShakeTimer - deltaSeconds);
            float t = _cameraShakeTimer / CameraShakeDuration;
            float strength = _cameraShakeStrength * t;
            float x = ((float)_random.NextDouble() * 2f - 1f) * strength;
            float y = ((float)_random.NextDouble() * 2f - 1f) * strength;
            _camera.ShakeOffset = new Vector2(x, y);
            return;
        }

        _camera.ShakeOffset = Vector2.Zero;
    }

    private Rectangle GetFullscreenRect()
    {
        Viewport viewport = GraphicsDevice.Viewport;
        if (_fullscreenRect.Width != viewport.Width || _fullscreenRect.Height != viewport.Height)
        {
            _fullscreenRect = new Rectangle(0, 0, viewport.Width, viewport.Height);
        }

        return _fullscreenRect;
    }

    private void LoadShaderDefaults()
    {
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", "shader_defaults.json");
            if (!File.Exists(path))
            {
                return;
            }

            string json = File.ReadAllText(path);
            ShaderDefaultsConfig? config = JsonSerializer.Deserialize<ShaderDefaultsConfig>(json);
            if (config != null)
            {
                ShaderLibrary.ApplyConfig(config);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ShaderLibrary] Failed to load shader defaults: {ex.Message}");
        }
    }


    private List<string> GetChapterLabels()
    {
        List<string> labels = new();
        foreach (Chapter chapter in _chapters.Chapters)
        {
            labels.Add($"CHAPTER {chapter.Id}: {chapter.Title}");
        }
        return labels;
    }

    protected override void UnloadContent()
    {
        _audio?.Dispose();
        base.UnloadContent();
    }

    private enum ScreenState
    {
        Title,
        Settings,
        ChapterSelect,
        Creator,
        Gameplay,
        Ending,
        Paused
    }
}
