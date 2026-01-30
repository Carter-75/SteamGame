using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.Rendering;

namespace SteamGame.UI;

public sealed class TitleScreen
{
    private readonly List<string> _items = new() { "START", "SETTINGS", "CREATOR", "EXIT" };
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
        string title = "THE LAST OBSERVER";
        Vector2 titleSize = font.MeasureString(title, 6f);
        Vector2 titlePos = new((viewport.Width - titleSize.X) * 0.5f, 90f);
        font.DrawString(spriteBatch, pixel, title, titlePos, palette.Light, 6f, 2, 4);

        Vector2 menuStart = new(0f, 320f);
        for (int i = 0; i < _items.Count; i++)
        {
            string item = _items[i];
            Color color = i == _selectedIndex ? palette.Accent : palette.Light * 0.75f;
            Vector2 itemSize = font.MeasureString(item, 4f);
            Vector2 itemPos = new((viewport.Width - itemSize.X) * 0.5f, menuStart.Y + i * 64f);
            font.DrawString(spriteBatch, pixel, item, itemPos, color, 4f, 2, 3);

            if (i == _selectedIndex)
            {
                Rectangle marker = new((int)itemPos.X - 36, (int)itemPos.Y + 6, 20, 20);
                spriteBatch.Draw(pixel, marker, palette.Accent * 0.85f);
            }
        }

        string hint = "UP/DOWN TO SELECT  ENTER TO CONFIRM";
        Vector2 hintSize = font.MeasureString(hint, 2f);
        Vector2 hintPos = new((viewport.Width - hintSize.X) * 0.5f, viewport.Height - 80f);
        font.DrawString(spriteBatch, pixel, hint, hintPos, palette.Light * 0.5f, 2f, 1, 2);

        string lore = "A SYSTEM WATCHES. YOU DECIDE.";
        Vector2 loreSize = font.MeasureString(lore, 2.5f);
        Vector2 lorePos = new((viewport.Width - loreSize.X) * 0.5f, 220f);
        font.DrawString(spriteBatch, pixel, lore, lorePos, palette.Light * 0.55f, 2.5f, 1, 2);
    }

    private int GetHoverIndex(Point mousePosition, BitmapFont font, Viewport viewport)
    {
        Vector2 menuStart = new(0f, 320f);
        for (int i = 0; i < _items.Count; i++)
        {
            string item = _items[i];
            Vector2 itemSize = font.MeasureString(item, 4f);
            Vector2 itemPos = new((viewport.Width - itemSize.X) * 0.5f, menuStart.Y + i * 64f);
            Rectangle bounds = new((int)itemPos.X - 10, (int)itemPos.Y - 6, (int)itemSize.X + 20, (int)itemSize.Y + 12);
            if (bounds.Contains(mousePosition))
            {
                return i;
            }
        }

        return -1;
    }
}
