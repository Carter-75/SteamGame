using Microsoft.Xna.Framework;
using SteamGame.Rendering;

namespace SteamGame.Gameplay;

public sealed class Chapter
{
    public Chapter(int id, string title, Vector2 spawn, Vector2 goal, ZoneId zone)
    {
        Id = id;
        Title = title;
        Spawn = spawn;
        Goal = goal;
        Zone = zone;
    }

    public int Id { get; }
    public string Title { get; }
    public Vector2 Spawn { get; }
    public Vector2 Goal { get; }
    public ZoneId Zone { get; }
}
