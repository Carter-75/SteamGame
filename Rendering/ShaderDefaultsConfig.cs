using System.Collections.Generic;

namespace SteamGame.Rendering;

public sealed class ShaderDefaultsConfig
{
    public int Version { get; set; } = 1;
    public Dictionary<string, int> ZoneDefaults { get; set; } = new();
    public Dictionary<int, int> ShaderMaxParticles { get; set; } = new();
}