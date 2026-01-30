using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SteamGame.Rendering;

namespace SteamGame.Gameplay;

public sealed class ChapterManager
{
    private readonly List<Chapter> _chapters;
    private readonly Dictionary<int, ChapterLayout> _layouts = new();
    private int _currentIndex;

    public ChapterManager(float groundY)
    {
        List<Chapter> defaults = new()
        {
            new(1, "ECHO WARD", new Vector2(140f, groundY - 54f), new Vector2(1400f, groundY - 54f), ZoneId.DormantMorning)
        };

        if (ChapterStorage.TryLoad(out List<ChapterLayout> layouts))
        {
            layouts.Sort((a, b) => a.Id.CompareTo(b.Id));
            _chapters = new List<Chapter>(defaults);
            foreach (ChapterLayout layout in layouts)
            {
                Chapter custom = new(layout.Id, layout.Title, layout.Spawn, layout.Goal, layout.Zone);
                layout.ShaderId = ShaderLibrary.Get(layout.ShaderId).Id;
                int index = _chapters.FindIndex(ch => ch.Id == layout.Id);
                if (index >= 0)
                {
                    _chapters[index] = custom;
                }
                else
                {
                    _chapters.Add(custom);
                }
                _layouts[layout.Id] = layout;
            }
            _chapters.Sort((a, b) => a.Id.CompareTo(b.Id));
        }
        else
        {
            _chapters = defaults;
        }
    }

    public IReadOnlyList<Chapter> Chapters => _chapters;

    public Chapter Current => _chapters[_currentIndex];

    public int CurrentIndex => _currentIndex;

    public bool TryGetLayout(int chapterId, out ChapterLayout layout)
    {
        return _layouts.TryGetValue(chapterId, out layout);
    }

    public void SetChapter(int index)
    {
        _currentIndex = Math.Clamp(index, 0, _chapters.Count - 1);
    }
}
