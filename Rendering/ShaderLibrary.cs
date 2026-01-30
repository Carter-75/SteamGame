using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace SteamGame.Rendering;

public static class ShaderLibrary
{
    public const int DefaultId = 3;
    private static readonly Dictionary<ZoneId, int> ZoneDefaults = new()
    {
        { ZoneId.DormantMorning, 3 },
        { ZoneId.ActiveMidday, 1 },
        { ZoneId.CollapseEvening, 8 },
        { ZoneId.FinalNight, 9 }
    };
    private static readonly Dictionary<int, int> ShaderMaxParticles = new();
    private static readonly HashSet<int> MissingProfileLog = new();

    private static readonly ShaderProfile[] Profiles =
    {
        new ShaderProfile(0, "ECHO WARD", new Color(22, 34, 48), 0.10f, 0.25f, 0.15f,
            new ParticleStyle(new Color(140, 180, 220), 0.25f, new Vector2(-8, -12), new Vector2(8, -22), 2f, 4f, 1.2f, 2.6f, 8f, 0.2f),
            new ParticleStyle(new Color(160, 190, 220), 0.35f, new Vector2(-12, -18), new Vector2(12, -32), 4f, 10f, 1.0f, 2.2f, 18f, 0.3f)),
        new ShaderProfile(1, "SILENT GRID", new Color(10, 12, 14), 0.12f, 0.35f, 0.18f,
            new ParticleStyle(new Color(120, 120, 140), 0.18f, new Vector2(-6, -10), new Vector2(6, -18), 2f, 3f, 1.0f, 2.0f, 6f, 0.25f),
            new ParticleStyle(new Color(160, 160, 170), 0.30f, new Vector2(-10, -16), new Vector2(10, -28), 4f, 9f, 1.2f, 2.4f, 16f, 0.35f)),
        new ShaderProfile(2, "GHOSTLINE", new Color(8, 20, 28), 0.14f, 0.30f, 0.2f,
            new ParticleStyle(new Color(120, 170, 210), 0.22f, new Vector2(-10, -14), new Vector2(10, -24), 2f, 4f, 1.0f, 2.4f, 10f, 0.25f),
            new ParticleStyle(new Color(180, 210, 230), 0.35f, new Vector2(-14, -20), new Vector2(14, -34), 4f, 10f, 1.0f, 2.2f, 20f, 0.35f)),
        new ShaderProfile(3, "COLD CIRCUIT", new Color(20, 30, 40), 0.08f, 0.25f, 0.12f,
            new ParticleStyle(new Color(130, 170, 210), 0.22f, new Vector2(-10, -12), new Vector2(10, -20), 2f, 4f, 1.2f, 2.4f, 8f, 0.2f),
            new ParticleStyle(new Color(170, 200, 230), 0.30f, new Vector2(-12, -18), new Vector2(12, -28), 4f, 10f, 1.0f, 2.0f, 18f, 0.3f)),
        new ShaderProfile(4, "NULL HORIZON", new Color(8, 10, 12), 0.16f, 0.4f, 0.2f,
            new ParticleStyle(new Color(80, 90, 100), 0.18f, new Vector2(-6, -10), new Vector2(6, -16), 2f, 3f, 1.0f, 2.2f, 6f, 0.25f),
            new ParticleStyle(new Color(130, 140, 150), 0.30f, new Vector2(-10, -16), new Vector2(10, -24), 4f, 9f, 1.0f, 2.0f, 14f, 0.3f)),
        new ShaderProfile(5, "OBSERVER RUN", new Color(30, 26, 20), 0.12f, 0.35f, 0.15f,
            new ParticleStyle(new Color(180, 140, 90), 0.22f, new Vector2(-12, -10), new Vector2(12, -18), 2f, 4f, 1.0f, 2.3f, 10f, 0.2f),
            new ParticleStyle(new Color(210, 170, 120), 0.32f, new Vector2(-14, -16), new Vector2(14, -28), 4f, 10f, 1.0f, 2.4f, 20f, 0.35f)),
        new ShaderProfile(6, "IRON VEIL", new Color(18, 18, 20), 0.14f, 0.32f, 0.18f,
            new ParticleStyle(new Color(140, 140, 150), 0.20f, new Vector2(-10, -12), new Vector2(10, -20), 2f, 4f, 1.0f, 2.2f, 8f, 0.25f),
            new ParticleStyle(new Color(190, 190, 200), 0.32f, new Vector2(-12, -18), new Vector2(12, -28), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f)),
        new ShaderProfile(7, "GLASS DUST", new Color(20, 24, 30), 0.11f, 0.28f, 0.22f,
            new ParticleStyle(new Color(160, 190, 210), 0.22f, new Vector2(-8, -10), new Vector2(8, -18), 2f, 4f, 1.0f, 2.3f, 10f, 0.2f),
            new ParticleStyle(new Color(200, 220, 230), 0.35f, new Vector2(-12, -18), new Vector2(12, -28), 4f, 11f, 1.0f, 2.2f, 20f, 0.35f)),
        new ShaderProfile(8, "STATIC FALL", new Color(25, 18, 22), 0.15f, 0.4f, 0.2f,
            new ParticleStyle(new Color(200, 130, 130), 0.22f, new Vector2(-10, -14), new Vector2(10, -22), 2f, 4f, 1.0f, 2.2f, 8f, 0.25f),
            new ParticleStyle(new Color(230, 160, 160), 0.32f, new Vector2(-14, -20), new Vector2(14, -30), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f)),
        new ShaderProfile(9, "NIGHT PROTOCOL", new Color(8, 8, 12), 0.18f, 0.45f, 0.2f,
            new ParticleStyle(new Color(110, 130, 170), 0.18f, new Vector2(-8, -10), new Vector2(8, -18), 2f, 4f, 1.2f, 2.4f, 6f, 0.3f),
            new ParticleStyle(new Color(150, 180, 220), 0.30f, new Vector2(-10, -16), new Vector2(10, -26), 4f, 10f, 1.0f, 2.2f, 16f, 0.35f)),
        new ShaderProfile(10, "SABLE SPINE", new Color(24, 20, 16), 0.12f, 0.30f, 0.15f,
            new ParticleStyle(new Color(180, 150, 120), 0.2f, new Vector2(-10, -12), new Vector2(10, -20), 2f, 4f, 1.1f, 2.4f, 8f, 0.22f),
            new ParticleStyle(new Color(210, 180, 150), 0.32f, new Vector2(-12, -16), new Vector2(12, -28), 4f, 10f, 1.0f, 2.2f, 18f, 0.33f)),
        new ShaderProfile(11, "ECLIPSE DOCK", new Color(14, 18, 24), 0.14f, 0.33f, 0.2f,
            new ParticleStyle(new Color(120, 150, 200), 0.2f, new Vector2(-10, -12), new Vector2(10, -20), 2f, 4f, 1.1f, 2.4f, 8f, 0.25f),
            new ParticleStyle(new Color(160, 190, 230), 0.32f, new Vector2(-12, -18), new Vector2(12, -28), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f)),
        new ShaderProfile(12, "HALO LOCK", new Color(12, 18, 28), 0.13f, 0.28f, 0.18f,
            new ParticleStyle(new Color(160, 190, 220), 0.2f, new Vector2(-8, -12), new Vector2(8, -20), 2f, 4f, 1.0f, 2.2f, 9f, 0.25f),
            new ParticleStyle(new Color(200, 220, 240), 0.32f, new Vector2(-12, -18), new Vector2(12, -28), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f)),
        new ShaderProfile(13, "EMBER TRACE", new Color(32, 18, 12), 0.16f, 0.4f, 0.2f,
            new ParticleStyle(new Color(230, 120, 70), 0.22f, new Vector2(-10, -8), new Vector2(10, -16), 2f, 4f, 1.0f, 2.0f, 8f, 0.25f),
            new ParticleStyle(new Color(255, 160, 90), 0.32f, new Vector2(-12, -14), new Vector2(12, -24), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f)),
        new ShaderProfile(14, "FAULT CANAL", new Color(18, 26, 22), 0.14f, 0.35f, 0.22f,
            new ParticleStyle(new Color(140, 180, 160), 0.22f, new Vector2(-10, -10), new Vector2(10, -18), 2f, 4f, 1.0f, 2.2f, 8f, 0.25f),
            new ParticleStyle(new Color(180, 210, 190), 0.32f, new Vector2(-12, -16), new Vector2(12, -26), 4f, 10f, 1.0f, 2.2f, 18f, 0.35f))
    };

    public static int Count => Profiles.Length;

    public static int GetDefaultForZone(ZoneId zone)
    {
        return ZoneDefaults.TryGetValue(zone, out int id) ? id : DefaultId;
    }

    public static int GetMaxParticles(int shaderId)
    {
        if (ShaderMaxParticles.TryGetValue(shaderId, out int maxParticles))
        {
            return maxParticles;
        }

        int baseValue = 2200 + (shaderId % 4) * 150;
        return Math.Clamp(baseValue, 1800, 3200);
    }

    public static void ApplyConfig(ShaderDefaultsConfig config)
    {
        if (config.ZoneDefaults != null)
        {
            foreach ((string key, int id) in config.ZoneDefaults)
            {
                if (Enum.TryParse(key, out ZoneId zone))
                {
                    ZoneDefaults[zone] = id;
                }
            }
        }

        if (config.ShaderMaxParticles != null)
        {
            ShaderMaxParticles.Clear();
            foreach ((int key, int value) in config.ShaderMaxParticles)
            {
                ShaderMaxParticles[key] = value;
            }
        }
    }

    public static ShaderProfile Get(int id)
    {
        if (id < 0 || id >= Profiles.Length)
        {
            if (!MissingProfileLog.Contains(id))
            {
                MissingProfileLog.Add(id);
                Console.WriteLine($"[ShaderLibrary] Missing shader profile id {id}. Using wrapped id.");
            }
        }

        int safe = id % Profiles.Length;
        if (safe < 0)
        {
            safe += Profiles.Length;
        }
        return Profiles[safe];
    }

    public static string GetName(int id) => Get(id).Name;
}
