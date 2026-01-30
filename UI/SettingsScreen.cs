using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.Core;
using SteamGame.Rendering;

namespace SteamGame.UI;

public sealed class SettingsScreen
{
    private const int VolumeNotches = 100;
    private const float NotchStep = 1f / VolumeNotches;
    private int _selectedIndex;
    private readonly string[] _items =
    {
        "FULLSCREEN",
        "VSYNC",
        "MASTER VOLUME",
        "AMBIENT VOLUME",
        "MUSIC VOLUME",
        "SFX VOLUME",
        "BRIGHTNESS",
        "BACK"
    };
    private float _holdTimer;
    private const float HoldDelaySeconds = 0.25f;
    private const float RepeatRateSeconds = 0.05f;

    public void Update(InputState input, GameSettings settings, BitmapFont font, Viewport viewport, float deltaSeconds)
    {
        _settingsSnapshot = settings;
        if (input.IsNewKeyPress(Keys.Down))
        {
            _selectedIndex = (_selectedIndex + 1) % _items.Length;
        }

        if (input.IsNewKeyPress(Keys.Up))
        {
            _selectedIndex = (_selectedIndex - 1 + _items.Length) % _items.Length;
        }

        int hover = GetHoverIndex(input.MousePosition, font, viewport);
        if (hover >= 0)
        {
            _selectedIndex = hover;
        }

        if (input.IsNewKeyPress(Keys.Left))
        {
            AdjustSetting(settings, -NotchStep);
        }

        if (input.IsNewKeyPress(Keys.Right))
        {
            AdjustSetting(settings, NotchStep);
        }

        UpdateHeldVolumeInput(input, settings, deltaSeconds);

        if (input.ScrollDelta != 0 && (_selectedIndex >= 2 && _selectedIndex <= 6))
        {
            AdjustSetting(settings, input.ScrollDelta > 0 ? NotchStep : -NotchStep);
        }

        if (input.IsNewKeyPress(Keys.Enter) || input.IsNewKeyPress(Keys.Space))
        {
            if (_selectedIndex == 0)
            {
                settings.Fullscreen = !settings.Fullscreen;
            }
            else if (_selectedIndex == 1)
            {
                settings.VSync = !settings.VSync;
            }
        }

        if (input.IsNewLeftClick)
        {
            if (_selectedIndex >= 2 && _selectedIndex <= 6)
            {
                AdjustSliderByClick(input.MousePosition, viewport, settings);
            }
            if (_selectedIndex == 7)
            {
                _backClicked = true;
            }
        }
    }

    public bool IsBackPressed(InputState input, BitmapFont font, Viewport viewport)
    {
        if (_backClicked)
        {
            _backClicked = false;
            return true;
        }

        if (input.IsNewKeyPress(Keys.Escape))
        {
            return true;
        }

        if (_selectedIndex == 7 && (input.IsNewKeyPress(Keys.Enter) || input.IsNewKeyPress(Keys.Space)))
        {
            return true;
        }

        if (input.IsNewLeftClick)
        {
            int hover = GetHoverIndex(input.MousePosition, font, viewport);
            if (hover == 7)
            {
                return true;
            }
        }

        return false;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport, GameSettings settings)
    {
        string header = "SETTINGS";
        Vector2 headerSize = font.MeasureString(header, 4.5f);
        font.DrawString(spriteBatch, pixel, header, new Vector2((viewport.Width - headerSize.X) * 0.5f, 120f), palette.Light, 4.5f, 2, 3);

        float startY = 260f;
        for (int i = 0; i < _items.Length; i++)
        {
            string label = _items[i];
            string value = GetValue(label, settings);
            string line = label + " : " + value;
            Color color = i == _selectedIndex ? palette.Accent : palette.Light * 0.75f;
            Vector2 size = font.MeasureString(line, 3f);
            font.DrawString(spriteBatch, pixel, line, new Vector2((viewport.Width - size.X) * 0.5f, startY + i * 56f), color, 3f, 2, 3);

            if (i == 2)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                DrawSlider(spriteBatch, pixel, slider, palette, settings.MasterVolume);
            }
            if (i == 3)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                DrawSlider(spriteBatch, pixel, slider, palette, settings.AmbientVolume);
            }
            if (i == 4)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                DrawSlider(spriteBatch, pixel, slider, palette, settings.MusicVolume);
            }
            if (i == 5)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                DrawSlider(spriteBatch, pixel, slider, palette, settings.SfxVolume);
            }
            if (i == 6)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                DrawSlider(spriteBatch, pixel, slider, palette, settings.Brightness);

                Rectangle preview = new(slider.Right + 16, slider.Y - 6, 64, slider.Height + 12);
                spriteBatch.Draw(pixel, preview, Color.White * (0.15f + settings.Brightness * 0.85f));
            }
        }

        string hint = "LEFT/RIGHT TO ADJUST  ESC TO RETURN";
        Vector2 hintSize = font.MeasureString(hint, 2f);
        font.DrawString(spriteBatch, pixel, hint, new Vector2((viewport.Width - hintSize.X) * 0.5f, viewport.Height - 90f), palette.Light * 0.5f, 2f, 1, 2);

        string target = "TARGET VISIBILITY: 30-40%";
        Vector2 targetSize = font.MeasureString(target, 2f);
        font.DrawString(spriteBatch, pixel, target, new Vector2((viewport.Width - targetSize.X) * 0.5f, viewport.Height - 60f), palette.Light * 0.45f, 2f, 1, 2);
    }

    private string GetValue(string label, GameSettings settings)
    {
        return label switch
        {
            "FULLSCREEN" => settings.Fullscreen ? "ON" : "OFF",
            "VSYNC" => settings.VSync ? "ON" : "OFF",
            "MASTER VOLUME" => ((int)MathF.Round(settings.MasterVolume * 100f)).ToString() + "%",
            "AMBIENT VOLUME" => ((int)MathF.Round(settings.AmbientVolume * 100f)).ToString() + "%",
            "MUSIC VOLUME" => ((int)MathF.Round(settings.MusicVolume * 100f)).ToString() + "%",
            "SFX VOLUME" => ((int)MathF.Round(settings.SfxVolume * 100f)).ToString() + "%",
            "BRIGHTNESS" => ((int)MathF.Round(settings.Brightness * 100f)).ToString() + "%",
            _ => string.Empty
        };
    }

    private void AdjustSetting(GameSettings settings, float delta)
    {
        switch (_selectedIndex)
        {
            case 2:
                settings.MasterVolume = SnapVolume(settings.MasterVolume + delta);
                break;
            case 3:
                settings.AmbientVolume = SnapVolume(settings.AmbientVolume + delta);
                break;
            case 4:
                settings.MusicVolume = SnapVolume(settings.MusicVolume + delta);
                break;
            case 5:
                settings.SfxVolume = SnapVolume(settings.SfxVolume + delta);
                break;
            case 6:
                settings.Brightness = SnapVolume(settings.Brightness + delta);
                break;
        }
    }

    private int GetHoverIndex(Point mousePosition, BitmapFont font, Viewport viewport)
    {
        float startY = 260f;
        for (int i = 0; i < _items.Length; i++)
        {
            string label = _items[i];
            string line = label + " : " + GetValue(label, _settingsSnapshot);
            Vector2 size = font.MeasureString(line, 3f);
            Vector2 pos = new((viewport.Width - size.X) * 0.5f, startY + i * 56f);
            Rectangle bounds = new((int)pos.X - 10, (int)pos.Y - 6, (int)size.X + 20, (int)size.Y + 12);
            if (i >= 2 && i <= 6)
            {
                Rectangle slider = GetSliderRect(viewport, i);
                bounds = Rectangle.Union(bounds, slider);
            }
            if (bounds.Contains(mousePosition))
            {
                return i;
            }
        }

        return -1;
    }

    private void AdjustSliderByClick(Point mousePosition, Viewport viewport, GameSettings settings)
    {
        Rectangle slider = GetSliderRect(viewport, _selectedIndex);
        if (!slider.Contains(mousePosition))
        {
            return;
        }

        float ratio = (mousePosition.X - slider.X) / (float)slider.Width;
        int notch = (int)MathF.Round(MathHelper.Clamp(ratio, 0f, 1f) * VolumeNotches);
        float value = notch / (float)VolumeNotches;
        switch (_selectedIndex)
        {
            case 2:
                settings.MasterVolume = value;
                break;
            case 3:
                settings.AmbientVolume = value;
                break;
            case 4:
                settings.MusicVolume = value;
                break;
            case 5:
                settings.SfxVolume = value;
                break;
            case 6:
                settings.Brightness = value;
                break;
        }
    }

    private void UpdateHeldVolumeInput(InputState input, GameSettings settings, float deltaSeconds)
    {
        if (_selectedIndex < 2 || _selectedIndex > 6)
        {
            _holdTimer = 0f;
            return;
        }

        int direction = 0;
        if (input.IsKeyDown(Keys.Left))
        {
            direction -= 1;
        }

        if (input.IsKeyDown(Keys.Right))
        {
            direction += 1;
        }

        if (direction == 0)
        {
            _holdTimer = 0f;
            return;
        }

        _holdTimer += deltaSeconds;
        if (_holdTimer < HoldDelaySeconds)
        {
            return;
        }

        float repeatTime = _holdTimer - HoldDelaySeconds;
        int steps = (int)(repeatTime / RepeatRateSeconds);
        if (steps > 0)
        {
            AdjustSetting(settings, direction * steps * NotchStep);
            _holdTimer -= steps * RepeatRateSeconds;
        }
    }

    private Rectangle GetSliderRect(Viewport viewport, int rowIndex)
    {
        int width = 360;
        int height = 12;
        int x = (viewport.Width - width) / 2;
        int y = 260 + rowIndex * 56 + 34;
        return new Rectangle(x, y, width, height);
    }

    private void DrawSlider(SpriteBatch spriteBatch, Texture2D pixel, Rectangle bounds, ZonePalette palette, float value)
    {
        spriteBatch.Draw(pixel, bounds, palette.Foreground * 0.4f);

        int filledNotches = (int)MathF.Round(value * VolumeNotches);
        float notchWidth = bounds.Width / (float)VolumeNotches;
        for (int i = 0; i <= VolumeNotches; i++)
        {
            int x = (int)MathF.Round(bounds.X + i * notchWidth);
            int w = Math.Max(1, (int)MathF.Round(notchWidth) - 1);
            Rectangle notch = new(x, bounds.Y, w, bounds.Height);
            Color color = i <= filledNotches ? palette.Accent : palette.Light * 0.25f;
            spriteBatch.Draw(pixel, notch, color);
        }
    }

    private static float SnapVolume(float value)
    {
        float clamped = MathHelper.Clamp(value, 0f, 1f);
        int notch = (int)MathF.Round(clamped * VolumeNotches);
        return notch / (float)VolumeNotches;
    }

    private bool _backClicked;
    private GameSettings _settingsSnapshot = new();
}
