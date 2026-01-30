#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Xna.Framework;
using SteamGame.Rendering;

namespace SteamGame.Gameplay;

public static class ChapterStorage
{
    private const string FileName = "chapters.json";
    private const string AutosaveFileName = "chapters_autosave.json";
    private const string ExportFileName = "chapters_export.json";
    private const string CodeExportFileName = "ChaptersExport.cs";
    private const string PendingPublishFileName = "chapters_pending.json";
    private const int CurrentVersion = 1;

    public static string GetStoragePath()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SteamGame");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, FileName);
    }

    public static string GetAutosavePath()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SteamGame");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, AutosaveFileName);
    }

    public static string GetPendingPublishPath()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SteamGame");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, PendingPublishFileName);
    }

    public static string GetExportPath()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SteamGameExports");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, ExportFileName);
    }

    public static string GetCodeExportPath()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SteamGameExports");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, CodeExportFileName);
    }

    public static bool TryLoad(out List<ChapterLayout> layouts)
    {
        return TryLoadFromPath(GetStoragePath(), out layouts);
    }

    private static bool NeedsLegacyHazardMigration(List<ChapterLayout> layouts)
    {
        foreach (ChapterLayout layout in layouts)
        {
            if (layout.Hazards.Count == 0)
            {
                continue;
            }

            bool allDefault = true;
            foreach (HazardData hazard in layout.Hazards)
            {
                if (hazard.Bounds != Rectangle.Empty)
                {
                    allDefault = false;
                    break;
                }
            }

            if (allDefault)
            {
                return true;
            }
        }

        return false;
    }

    private static List<ChapterLayout> ConvertLegacyLayouts(List<LegacyChapterLayout> legacyLayouts)
    {
        List<ChapterLayout> converted = new();
        foreach (LegacyChapterLayout legacy in legacyLayouts)
        {
            ChapterLayout layout = new()
            {
                Id = legacy.Id,
                Title = legacy.Title ?? string.Empty,
                Zone = legacy.Zone,
                Spawn = legacy.Spawn,
                Checkpoint = legacy.Checkpoint,
                Goal = legacy.Goal,
                Door = legacy.Door,
                Switch = legacy.Switch,
                RollingRock = legacy.RollingRock,
                Brightness = legacy.Brightness,
                ShaderId = legacy.ShaderId,
                Platforms = legacy.Platforms ?? new List<PlatformData>(),
                Spikes = legacy.Spikes ?? new List<SpikeTrapData>(),
                MovingPlatforms = legacy.MovingPlatforms ?? new List<MovingPlatformData>(),
                LaserGates = legacy.LaserGates ?? new List<LaserGateData>(),
                SteamEmitters = legacy.SteamEmitters ?? new List<SteamEmitterData>(),
                SpawnSize = new Vector2(28f, 54f),
                GoalSize = new Vector2(28f, 54f),
                CheckpointSize = new Vector2(28f, 54f)
            };

            if (legacy.Hazards != null)
            {
                foreach (Rectangle hazard in legacy.Hazards)
                {
                    layout.Hazards.Add(new HazardData { Bounds = hazard, Rotation = 0f });
                }
            }

            converted.Add(layout);
        }

        return converted;
    }

    public static void Save(List<ChapterLayout> layouts)
    {
        WriteLayouts(GetAutosavePath(), layouts);
    }

    public static void Publish(List<ChapterLayout> layouts)
    {
        WriteLayouts(GetStoragePath(), layouts);
    }

    public static void QueuePublish(List<ChapterLayout> layouts)
    {
        WriteLayouts(GetPendingPublishPath(), layouts);
    }

    public static bool PublishPendingIfAny()
    {
        string path = GetPendingPublishPath();
        if (!File.Exists(path))
        {
            return false;
        }

        if (!TryLoadFromPath(path, out List<ChapterLayout> layouts))
        {
            return false;
        }

        Publish(layouts);
        File.Delete(path);
        return true;
    }

    public static void Export(List<ChapterLayout> layouts)
    {
        WriteLayouts(GetExportPath(), layouts);
    }

    public static void ExportCode(List<ChapterLayout> layouts)
    {
        StringBuilder sb = new();
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using Microsoft.Xna.Framework;");
        sb.AppendLine();
        sb.AppendLine("namespace SteamGame.Gameplay;");
        sb.AppendLine();
        sb.AppendLine("public static class ChapterCodeExport");
        sb.AppendLine("{");
        sb.AppendLine("    public static List<ChapterLayout> GetLayouts()");
        sb.AppendLine("    {");
        sb.AppendLine("        return new List<ChapterLayout>");
        sb.AppendLine("        {");

        foreach (ChapterLayout layout in layouts)
        {
            sb.AppendLine("            new ChapterLayout");
            sb.AppendLine("            {");
            sb.AppendLine($"                Id = {layout.Id},");
            sb.AppendLine($"                Title = \"{Escape(layout.Title)}\",");
            sb.AppendLine($"                Zone = ZoneId.{layout.Zone},");
            sb.AppendLine($"                Spawn = new Vector2({Format(layout.Spawn.X)}f, {Format(layout.Spawn.Y)}f),");
            sb.AppendLine($"                Checkpoint = new Vector2({Format(layout.Checkpoint.X)}f, {Format(layout.Checkpoint.Y)}f),");
            sb.AppendLine($"                Goal = new Vector2({Format(layout.Goal.X)}f, {Format(layout.Goal.Y)}f),");
            sb.AppendLine($"                Door = new Rectangle({layout.Door.X}, {layout.Door.Y}, {layout.Door.Width}, {layout.Door.Height}),");
            sb.AppendLine($"                Switch = new Rectangle({layout.Switch.X}, {layout.Switch.Y}, {layout.Switch.Width}, {layout.Switch.Height}),");
            sb.AppendLine($"                RollingRock = {(layout.RollingRock ? "true" : "false")},");
            sb.AppendLine($"                Brightness = {Format(layout.Brightness)}f,");
            sb.AppendLine($"                ShaderId = {layout.ShaderId},");
            sb.AppendLine($"                DoorRotation = {Format(layout.DoorRotation)}f,");
            sb.AppendLine($"                SwitchRotation = {Format(layout.SwitchRotation)}f,");
            sb.AppendLine($"                SpawnSize = new Vector2({Format(layout.SpawnSize.X)}f, {Format(layout.SpawnSize.Y)}f),");
            sb.AppendLine($"                GoalSize = new Vector2({Format(layout.GoalSize.X)}f, {Format(layout.GoalSize.Y)}f),");
            sb.AppendLine($"                CheckpointSize = new Vector2({Format(layout.CheckpointSize.X)}f, {Format(layout.CheckpointSize.Y)}f),");
            sb.AppendLine($"                SpawnRotation = {Format(layout.SpawnRotation)}f,");
            sb.AppendLine($"                GoalRotation = {Format(layout.GoalRotation)}f,");
            sb.AppendLine($"                CheckpointRotation = {Format(layout.CheckpointRotation)}f,");

            sb.AppendLine("                Platforms = new List<PlatformData>");
            sb.AppendLine("                {");
            foreach (PlatformData platform in layout.Platforms)
            {
                sb.AppendLine("                    new PlatformData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({platform.Bounds.X}, {platform.Bounds.Y}, {platform.Bounds.Width}, {platform.Bounds.Height}),");
                sb.AppendLine($"                        Rotation = {Format(platform.Rotation)}f");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                },");

            sb.AppendLine("                Hazards = new List<HazardData>");
            sb.AppendLine("                {");
            foreach (HazardData hazard in layout.Hazards)
            {
                sb.AppendLine("                    new HazardData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({hazard.Bounds.X}, {hazard.Bounds.Y}, {hazard.Bounds.Width}, {hazard.Bounds.Height}),");
                sb.AppendLine($"                        Rotation = {Format(hazard.Rotation)}f");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                },");

            sb.AppendLine("                Spikes = new List<SpikeTrapData>");
            sb.AppendLine("                {");
            foreach (SpikeTrapData spike in layout.Spikes)
            {
                sb.AppendLine("                    new SpikeTrapData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({spike.Bounds.X}, {spike.Bounds.Y}, {spike.Bounds.Width}, {spike.Bounds.Height}),");
                sb.AppendLine($"                        CycleSeconds = {Format(spike.CycleSeconds)}f,");
                sb.AppendLine($"                        ActiveSeconds = {Format(spike.ActiveSeconds)}f,");
                sb.AppendLine($"                        OffsetSeconds = {Format(spike.OffsetSeconds)}f,");
                sb.AppendLine($"                        Rotation = {Format(spike.Rotation)}f");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                },");

            sb.AppendLine("                MovingPlatforms = new List<MovingPlatformData>");
            sb.AppendLine("                {");
            foreach (MovingPlatformData moving in layout.MovingPlatforms)
            {
                sb.AppendLine("                    new MovingPlatformData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({moving.Bounds.X}, {moving.Bounds.Y}, {moving.Bounds.Width}, {moving.Bounds.Height}),");
                sb.AppendLine($"                        Amplitude = {Format(moving.Amplitude)}f,");
                sb.AppendLine($"                        Speed = {Format(moving.Speed)}f,");
                sb.AppendLine($"                        Rotation = {Format(moving.Rotation)}f,");
                sb.AppendLine($"                        Vertical = {(moving.Vertical ? "true" : "false")}");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                },");

            sb.AppendLine("                LaserGates = new List<LaserGateData>");
            sb.AppendLine("                {");
            foreach (LaserGateData gate in layout.LaserGates)
            {
                sb.AppendLine("                    new LaserGateData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({gate.Bounds.X}, {gate.Bounds.Y}, {gate.Bounds.Width}, {gate.Bounds.Height}),");
                sb.AppendLine($"                        CycleSeconds = {Format(gate.CycleSeconds)}f,");
                sb.AppendLine($"                        ActiveSeconds = {Format(gate.ActiveSeconds)}f,");
                sb.AppendLine($"                        OffsetSeconds = {Format(gate.OffsetSeconds)}f,");
                sb.AppendLine($"                        Rotation = {Format(gate.Rotation)}f");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                },");

            sb.AppendLine("                SteamEmitters = new List<SteamEmitterData>");
            sb.AppendLine("                {");
            foreach (SteamEmitterData emitter in layout.SteamEmitters)
            {
                sb.AppendLine("                    new SteamEmitterData");
                sb.AppendLine("                    {");
                sb.AppendLine($"                        Bounds = new Rectangle({emitter.Bounds.X}, {emitter.Bounds.Y}, {emitter.Bounds.Width}, {emitter.Bounds.Height}),");
                sb.AppendLine($"                        Intensity = {Format(emitter.Intensity)}f,");
                sb.AppendLine($"                        Rotation = {Format(emitter.Rotation)}f");
                sb.AppendLine("                    },");
            }
            sb.AppendLine("                }");

            sb.AppendLine("            },");
        }

        sb.AppendLine("        };\n    }");
        sb.AppendLine();
        sb.AppendLine("    private static string Escape(string value)");
        sb.AppendLine("    {");
        sb.AppendLine("        return value.Replace(\"\\\\\", \"\\\\\\\\\").Replace(\"\\\"\", \"\\\\\\\"\");");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    private static string Format(float value)");
        sb.AppendLine("    {");
        sb.AppendLine("        return value.ToString(\"0.###\", System.Globalization.CultureInfo.InvariantCulture);");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        File.WriteAllText(GetCodeExportPath(), sb.ToString());
        QueuePublish(layouts);
    }

    private static void WriteLayouts(string path, List<ChapterLayout> layouts)
    {
        ChapterLayoutFile file = new()
        {
            Version = CurrentVersion,
            Layouts = layouts
        };
        string json = JsonSerializer.Serialize(file, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(path, json);
    }

    private static bool TryLoadFromPath(string path, out List<ChapterLayout> layouts)
    {
        if (!File.Exists(path))
        {
            layouts = new List<ChapterLayout>();
            return false;
        }

        string json = File.ReadAllText(path);
        JsonSerializerOptions options = new()
        {
            PropertyNameCaseInsensitive = true
        };

        bool fromLegacy = false;
        string trimmed = json.TrimStart();
        if (trimmed.StartsWith("["))
        {
            layouts = JsonSerializer.Deserialize<List<ChapterLayout>>(json, options) ?? new List<ChapterLayout>();
            fromLegacy = true;
        }
        else
        {
            ChapterLayoutFile? file = JsonSerializer.Deserialize<ChapterLayoutFile>(json, options);
            layouts = file?.Layouts ?? new List<ChapterLayout>();
        }

        if (NeedsLegacyHazardMigration(layouts))
        {
            List<LegacyChapterLayout> legacyLayouts = JsonSerializer.Deserialize<List<LegacyChapterLayout>>(json, options) ?? new List<LegacyChapterLayout>();
            layouts = ConvertLegacyLayouts(legacyLayouts);
            fromLegacy = true;
        }

        EnsureShaderIds(layouts, fromLegacy);
        return layouts.Count > 0;
    }

    private static void EnsureShaderIds(List<ChapterLayout> layouts, bool fromLegacy)
    {
        foreach (ChapterLayout layout in layouts)
        {
            if (fromLegacy && layout.ShaderId == 0 && layout.Zone != ZoneId.DormantMorning)
            {
                layout.ShaderId = ShaderLibrary.GetDefaultForZone(layout.Zone);
            }

            if (layout.ShaderId < 0 || layout.ShaderId >= ShaderLibrary.Count)
            {
                Console.WriteLine($"[ChapterStorage] Invalid shader id {layout.ShaderId} for chapter {layout.Id}. Clamping.");
                layout.ShaderId = ShaderLibrary.GetDefaultForZone(layout.Zone);
            }
        }
    }

    private sealed class ChapterLayoutFile
    {
        public int Version { get; set; }
        public List<ChapterLayout> Layouts { get; set; } = new();
    }

    public static void DeleteStorage()
    {
        string path = GetStoragePath();
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static string Escape(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private static string Format(float value)
    {
        return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class LegacyChapterLayout
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public ZoneId Zone { get; set; }
        public Vector2 Spawn { get; set; }
        public Vector2 Checkpoint { get; set; }
        public Vector2 Goal { get; set; }
        public Rectangle Door { get; set; }
        public Rectangle Switch { get; set; }
        public bool RollingRock { get; set; }
        public float Brightness { get; set; } = -1f;
        public int ShaderId { get; set; }
        public List<PlatformData>? Platforms { get; set; }
        public List<Rectangle>? Hazards { get; set; }
        public List<SpikeTrapData>? Spikes { get; set; }
        public List<MovingPlatformData>? MovingPlatforms { get; set; }
        public List<LaserGateData>? LaserGates { get; set; }
        public List<SteamEmitterData>? SteamEmitters { get; set; }
    }
}
