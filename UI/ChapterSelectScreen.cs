using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.Rendering;

namespace SteamGame.UI;

public sealed class ChapterSelectScreen
{
    private int _selectedIndex;

    public void Update(InputState input, BitmapFont font, Viewport viewport, IReadOnlyList<string> chapters)
    {
        if (input.IsNewKeyPress(Keys.Down))
        {
            _selectedIndex = (_selectedIndex + 1) % chapters.Count;
        }

        if (input.IsNewKeyPress(Keys.Up))
        {
            _selectedIndex = (_selectedIndex - 1 + chapters.Count) % chapters.Count;
        }

        int hover = GetHoverIndex(input.MousePosition, font, viewport, chapters);
        if (hover >= 0)
        {
            _selectedIndex = hover;
        }
    }

    public bool TryConfirm(InputState input, BitmapFont font, Viewport viewport, IReadOnlyList<string> chapters, out int selection)
    {
        if (input.IsNewKeyPress(Keys.Enter) || input.IsNewKeyPress(Keys.Space))
        {
            selection = _selectedIndex;
            return true;
        }

        if (input.IsNewLeftClick)
        {
            int hover = GetHoverIndex(input.MousePosition, font, viewport, chapters);
            if (hover >= 0)
            {
                selection = hover;
                return true;
            }
        }

        selection = -1;
        return false;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, ZonePalette palette, Viewport viewport, IReadOnlyList<string> chapters)
    {
        string header = "CHAPTER SELECT";
        Vector2 headerSize = font.MeasureString(header, 4.5f);
        font.DrawString(spriteBatch, pixel, header, new Vector2((viewport.Width - headerSize.X) * 0.5f, 120f), palette.Light, 4.5f, 2, 3);

        float startY = 260f;
        for (int i = 0; i < chapters.Count; i++)
        {
            string line = chapters[i];
            Color color = i == _selectedIndex ? palette.Accent : palette.Light * 0.75f;
            Vector2 size = font.MeasureString(line, 3f);
            font.DrawString(spriteBatch, pixel, line, new Vector2((viewport.Width - size.X) * 0.5f, startY + i * 56f), color, 3f, 2, 3);
        }

        string hint = "ENTER TO SELECT  ESC TO BACK";
        Vector2 hintSize = font.MeasureString(hint, 2f);
        font.DrawString(spriteBatch, pixel, hint, new Vector2((viewport.Width - hintSize.X) * 0.5f, viewport.Height - 90f), palette.Light * 0.5f, 2f, 1, 2);
    }

    private int GetHoverIndex(Point mousePosition, BitmapFont font, Viewport viewport, IReadOnlyList<string> chapters)
    {
        float startY = 260f;
        for (int i = 0; i < chapters.Count; i++)
        {
            string line = chapters[i];
            Vector2 size = font.MeasureString(line, 3f);
            Vector2 pos = new((viewport.Width - size.X) * 0.5f, startY + i * 56f);
            Rectangle bounds = new((int)pos.X - 10, (int)pos.Y - 6, (int)size.X + 20, (int)size.Y + 12);
            if (bounds.Contains(mousePosition))
            {
                return i;
            }
        }

        return -1;
    }
}
