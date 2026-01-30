using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.Rendering;

namespace SteamGame.UI;

public sealed class PauseScreen
{
    private readonly List<string> _items = new() { "RESUME", "SETTINGS", "CHAPTER SELECT", "RESTART RUN", "EXIT" };
    private int _selectedIndex;

    public int SelectedIndex => _selectedIndex;

    public void Update(InputState input, BitmapFont font, Viewport viewport)
    {
        if (input.IsNewKeyPress(Keys.Down))
        {
            _selectedIndex = (_selectedIndex + 1) % _items.Count;
        }

        if (input.IsNewKeyPress(Keys.Up))
        {
            _selectedIndex = (_selectedIndex - 1 + _items.Count) % _items.Count;
        }

        int hover = GetHoverIndex(input.MousePosition, font, viewport);
        if (hover >= 0)
        {
            _selectedIndex = hover;
        }
    }

    public bool TryConfirm(InputState input, BitmapFont font, Viewport viewport, out int selection)
    {
        if (input.IsNewKeyPress(Keys.Enter) || input.IsNewKeyPress(Keys.Space))
        {
            selection = _selectedIndex;
            return true;
        }

        if (input.IsNewLeftClick)
        {
            int hover = GetHoverIndex(input.MousePosition, font, viewport);
            if (hover >= 0)
            {
                selection = hover;
                return true;
            }
        }

        selection = -1;
        return false;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport)
    {
        Rectangle shade = new(0, 0, viewport.Width, viewport.Height);
        spriteBatch.Draw(pixel, shade, palette.Background * 0.65f);

        string header = "PAUSED";
        Vector2 headerSize = font.MeasureString(header, 4.5f);
        font.DrawString(spriteBatch, pixel, header, new Vector2((viewport.Width - headerSize.X) * 0.5f, 130f), palette.Light, 4.5f, 2, 3);

        float startY = 280f;
        for (int i = 0; i < _items.Count; i++)
        {
            string item = _items[i];
            Color color = i == _selectedIndex ? palette.Accent : palette.Light * 0.75f;
            Vector2 size = font.MeasureString(item, 3.2f);
            font.DrawString(spriteBatch, pixel, item, new Vector2((viewport.Width - size.X) * 0.5f, startY + i * 58f), color, 3.2f, 2, 3);
        }

        string hint = "ENTER TO SELECT  ESC TO RESUME";
        Vector2 hintSize = font.MeasureString(hint, 2f);
        font.DrawString(spriteBatch, pixel, hint, new Vector2((viewport.Width - hintSize.X) * 0.5f, viewport.Height - 90f), palette.Light * 0.5f, 2f, 1, 2);
    }

    private int GetHoverIndex(Point mousePosition, BitmapFont font, Viewport viewport)
    {
        float startY = 280f;
        for (int i = 0; i < _items.Count; i++)
        {
            string item = _items[i];
            Vector2 size = font.MeasureString(item, 3.2f);
            Vector2 pos = new((viewport.Width - size.X) * 0.5f, startY + i * 58f);
            Rectangle bounds = new((int)pos.X - 10, (int)pos.Y - 6, (int)size.X + 20, (int)size.Y + 12);
            if (bounds.Contains(mousePosition))
            {
                return i;
            }
        }

        return -1;
    }
}
