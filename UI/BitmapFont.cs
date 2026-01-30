using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SteamGame.UI;

public sealed class BitmapFont
{
    private readonly Dictionary<char, string[]> _glyphs;
    private readonly int _glyphWidth;
    private readonly int _glyphHeight;

    public BitmapFont(int glyphWidth = 5, int glyphHeight = 7)
    {
        _glyphWidth = glyphWidth;
        _glyphHeight = glyphHeight;
        _glyphs = BuildGlyphs();
    }

    public void DrawString(SpriteBatch spriteBatch, Texture2D pixel, string text, Vector2 position, Color color, float scale = 1f, int letterSpacing = 1, int lineSpacing = 2)
    {
        Vector2 cursor = position;
        foreach (char raw in text)
        {
            char c = char.ToUpperInvariant(raw);
            if (c == '\n')
            {
                cursor.X = position.X;
                cursor.Y += (_glyphHeight + lineSpacing) * scale;
                continue;
            }

            if (!_glyphs.TryGetValue(c, out string[] rows))
            {
                rows = _glyphs['?'];
            }

            for (int y = 0; y < _glyphHeight; y++)
            {
                string row = rows[y];
                for (int x = 0; x < _glyphWidth; x++)
                {
                    if (row[x] != '1')
                    {
                        continue;
                    }

                    Rectangle pixelRect = new(
                        (int)(cursor.X + x * scale),
                        (int)(cursor.Y + y * scale),
                        (int)MathF.Ceiling(scale),
                        (int)MathF.Ceiling(scale));
                    spriteBatch.Draw(pixel, pixelRect, color);
                }
            }

            cursor.X += (_glyphWidth + letterSpacing) * scale;
        }
    }

    public Vector2 MeasureString(string text, float scale = 1f, int letterSpacing = 1, int lineSpacing = 2)
    {
        float width = 0f;
        float maxWidth = 0f;
        float height = _glyphHeight * scale;

        foreach (char raw in text)
        {
            char c = char.ToUpperInvariant(raw);
            if (c == '\n')
            {
                maxWidth = MathF.Max(maxWidth, width);
                width = 0f;
                height += (_glyphHeight + lineSpacing) * scale;
                continue;
            }

            width += (_glyphWidth + letterSpacing) * scale;
        }

        maxWidth = MathF.Max(maxWidth, width);
        return new Vector2(maxWidth, height);
    }

    private static Dictionary<char, string[]> BuildGlyphs()
    {
        return new Dictionary<char, string[]>
        {
            ['A'] = new[] {"01110","10001","10001","11111","10001","10001","10001"},
            ['B'] = new[] {"11110","10001","10001","11110","10001","10001","11110"},
            ['C'] = new[] {"01111","10000","10000","10000","10000","10000","01111"},
            ['D'] = new[] {"11110","10001","10001","10001","10001","10001","11110"},
            ['E'] = new[] {"11111","10000","10000","11110","10000","10000","11111"},
            ['F'] = new[] {"11111","10000","10000","11110","10000","10000","10000"},
            ['G'] = new[] {"01111","10000","10000","10011","10001","10001","01110"},
            ['H'] = new[] {"10001","10001","10001","11111","10001","10001","10001"},
            ['I'] = new[] {"11111","00100","00100","00100","00100","00100","11111"},
            ['J'] = new[] {"00111","00010","00010","00010","00010","10010","01100"},
            ['K'] = new[] {"10001","10010","10100","11000","10100","10010","10001"},
            ['L'] = new[] {"10000","10000","10000","10000","10000","10000","11111"},
            ['M'] = new[] {"10001","11011","10101","10101","10001","10001","10001"},
            ['N'] = new[] {"10001","11001","10101","10011","10001","10001","10001"},
            ['O'] = new[] {"01110","10001","10001","10001","10001","10001","01110"},
            ['P'] = new[] {"11110","10001","10001","11110","10000","10000","10000"},
            ['Q'] = new[] {"01110","10001","10001","10001","10101","10010","01101"},
            ['R'] = new[] {"11110","10001","10001","11110","10100","10010","10001"},
            ['S'] = new[] {"01111","10000","10000","01110","00001","00001","11110"},
            ['T'] = new[] {"11111","00100","00100","00100","00100","00100","00100"},
            ['U'] = new[] {"10001","10001","10001","10001","10001","10001","01110"},
            ['V'] = new[] {"10001","10001","10001","10001","10001","01010","00100"},
            ['W'] = new[] {"10001","10001","10001","10101","10101","10101","01010"},
            ['X'] = new[] {"10001","10001","01010","00100","01010","10001","10001"},
            ['Y'] = new[] {"10001","10001","01010","00100","00100","00100","00100"},
            ['Z'] = new[] {"11111","00001","00010","00100","01000","10000","11111"},
            ['0'] = new[] {"01110","10001","10011","10101","11001","10001","01110"},
            ['1'] = new[] {"00100","01100","00100","00100","00100","00100","01110"},
            ['2'] = new[] {"01110","10001","00001","00010","00100","01000","11111"},
            ['3'] = new[] {"11110","00001","00001","01110","00001","00001","11110"},
            ['4'] = new[] {"00010","00110","01010","10010","11111","00010","00010"},
            ['5'] = new[] {"11111","10000","10000","11110","00001","00001","11110"},
            ['6'] = new[] {"01110","10000","10000","11110","10001","10001","01110"},
            ['7'] = new[] {"11111","00001","00010","00100","01000","01000","01000"},
            ['8'] = new[] {"01110","10001","10001","01110","10001","10001","01110"},
            ['9'] = new[] {"01110","10001","10001","01111","00001","00001","01110"},
            [' '] = new[] {"00000","00000","00000","00000","00000","00000","00000"},
            ['-'] = new[] {"00000","00000","00000","11111","00000","00000","00000"},
            [':'] = new[] {"00000","00100","00100","00000","00100","00100","00000"},
            ['?'] = new[] {"01110","10001","00001","00010","00100","00000","00100"}
        };
    }
}
