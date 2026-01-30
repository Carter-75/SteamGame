using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SteamGame.Rendering;

public sealed class ShaderProfile
{
    public int Id { get; }
    public string Name { get; }
    public Color FogColor { get; }
    public float FogAlpha { get; }
    public float VignetteStrength { get; }
    public float GrainStrength { get; }
    public ParticleStyle AmbientParticles { get; }
    public ParticleStyle SteamParticles { get; }
    public ParticleStyle DustParticles { get; }
    public ParticleStyle SparkParticles { get; }
    public float ChromaticStrength { get; }
    public float AlarmPulseStrength { get; }
    public float LightShaftStrength { get; }
    public float FogComplianceShift { get; }
    public float DoorFadeStrength { get; }
    public float ChapterFadeStrength { get; }
    public float SilhouetteParallaxStrength { get; }
    public float SteamOcclusionStrength { get; }

    public ShaderProfile(
        int id,
        string name,
        Color fogColor,
        float fogAlpha,
        float vignetteStrength,
        float grainStrength,
        ParticleStyle ambientParticles,
        ParticleStyle steamParticles,
        ParticleStyle? dustParticles = null,
        ParticleStyle? sparkParticles = null,
        float chromaticStrength = -1f,
        float alarmPulseStrength = -1f,
        float lightShaftStrength = -1f,
        float fogComplianceShift = -1f,
        float doorFadeStrength = -1f,
        float chapterFadeStrength = -1f,
        float silhouetteParallaxStrength = -1f,
        float steamOcclusionStrength = -1f)
    {
        Id = id;
        Name = name;
        FogColor = fogColor;
        FogAlpha = fogAlpha;
        VignetteStrength = vignetteStrength;
        GrainStrength = grainStrength;
        AmbientParticles = ambientParticles;
        SteamParticles = steamParticles;
        DustParticles = dustParticles ?? new ParticleStyle(
            Color.Lerp(ambientParticles.Color, fogColor, 0.35f),
            MathHelper.Clamp(ambientParticles.Alpha * 0.55f, 0.05f, 0.35f),
            ambientParticles.MinVelocity * 0.6f,
            ambientParticles.MaxVelocity * 0.6f,
            ambientParticles.MinSize * 0.8f,
            ambientParticles.MaxSize * 0.9f,
            ambientParticles.MinLife * 0.9f,
            ambientParticles.MaxLife * 1.1f,
            ambientParticles.SpawnRate * 0.5f,
            ambientParticles.Drag * 0.8f);
        SparkParticles = sparkParticles ?? new ParticleStyle(
            Color.Lerp(steamParticles.Color, Color.White, 0.45f),
            MathHelper.Clamp(steamParticles.Alpha * 0.9f, 0.1f, 0.9f),
            steamParticles.MinVelocity * 1.8f,
            steamParticles.MaxVelocity * 2.2f,
            steamParticles.MinSize * 0.6f,
            steamParticles.MaxSize * 0.8f,
            steamParticles.MinLife * 0.5f,
            steamParticles.MaxLife * 0.7f,
            MathF.Max(1f, steamParticles.SpawnRate * 0.3f),
            steamParticles.Drag * 0.9f);
        ChromaticStrength = chromaticStrength < 0f
            ? 0.012f + 0.004f * (Id % 4) + GrainStrength * 0.04f
            : chromaticStrength;
        AlarmPulseStrength = alarmPulseStrength < 0f
            ? 0.08f + 0.02f * (Id % 3) + VignetteStrength * 0.15f
            : alarmPulseStrength;
        LightShaftStrength = lightShaftStrength < 0f
            ? 0.09f + 0.02f * (Id % 5) + FogAlpha * 0.25f
            : lightShaftStrength;
        FogComplianceShift = fogComplianceShift < 0f
            ? 0.35f + 0.05f * (Id % 4)
            : fogComplianceShift;
        DoorFadeStrength = doorFadeStrength < 0f ? 0.7f : doorFadeStrength;
        ChapterFadeStrength = chapterFadeStrength < 0f ? 0.9f : chapterFadeStrength;
        SilhouetteParallaxStrength = silhouetteParallaxStrength < 0f
            ? 0.06f + 0.02f * (Id % 4)
            : silhouetteParallaxStrength;
        SteamOcclusionStrength = steamOcclusionStrength < 0f
            ? 0.25f + 0.05f * (Id % 3)
            : steamOcclusionStrength;
    }

    public void DrawScreenOverlay(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Viewport viewport,
        float timeSeconds,
        float brightness,
        float compliance,
        bool alarmActive,
        float doorFade,
        float chapterFade,
        Color accentColor)
    {
        float fogPulse = 0.75f + 0.25f * MathF.Sin(timeSeconds * 0.6f + Id * 0.5f);
        float complianceFactor = MathHelper.Clamp(compliance / 10f, -1f, 1f);
        float complianceBoost = 1f + complianceFactor * FogComplianceShift;
        float fogIntensity = MathHelper.Clamp(FogAlpha * fogPulse * brightness * complianceBoost, 0f, 1f);
        if (fogIntensity > 0f)
        {
            Rectangle full = new(0, 0, viewport.Width, viewport.Height);
            spriteBatch.Draw(pixel, full, FogColor * fogIntensity);
        }

        if (LightShaftStrength > 0f)
        {
            int shaftCount = 3 + (Id % 3);
            float baseAlpha = LightShaftStrength * 0.12f;
            for (int i = 0; i < shaftCount; i++)
            {
                float t = timeSeconds * 0.3f + i * 1.1f + Id * 0.2f;
                int width = 80 + (int)(MathF.Abs(MathF.Sin(t)) * 140f);
                int x = (int)(MathF.Abs(MathF.Sin(t * 1.3f + i) * 0.5f + 0.5f) * (viewport.Width - width));
                Rectangle shaft = new(x, 0, width, viewport.Height);
                float alpha = baseAlpha * (0.6f + 0.4f * MathF.Sin(t * 2.1f));
                spriteBatch.Draw(pixel, shaft, accentColor * alpha);
            }
        }

        float vignette = MathHelper.Clamp(VignetteStrength * (1f - brightness * 0.6f), 0f, 1f);
        if (vignette > 0f)
        {
            int border = 48;
            Color edge = Color.Black * vignette;
            spriteBatch.Draw(pixel, new Rectangle(0, 0, viewport.Width, border), edge);
            spriteBatch.Draw(pixel, new Rectangle(0, viewport.Height - border, viewport.Width, border), edge);
            spriteBatch.Draw(pixel, new Rectangle(0, 0, border, viewport.Height), edge);
            spriteBatch.Draw(pixel, new Rectangle(viewport.Width - border, 0, border, viewport.Height), edge);
        }

        float grain = MathHelper.Clamp(GrainStrength * (1f - brightness * 0.7f), 0f, 1f);
        if (grain > 0f)
        {
            for (int i = 0; i < 40; i++)
            {
                float t = timeSeconds * 2.3f + i * 13.1f + Id * 0.7f;
                int x = (int)(MathF.Abs(MathF.Sin(t) * 437.1f) % viewport.Width);
                int y = (int)(MathF.Abs(MathF.Cos(t * 1.3f) * 312.7f) % viewport.Height);
                spriteBatch.Draw(pixel, new Rectangle(x, y, 2, 2), Color.White * (0.15f * grain));
            }
        }

        if (alarmActive && AlarmPulseStrength > 0f)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(timeSeconds * 6f + Id * 0.7f);
            float alpha = AlarmPulseStrength * pulse;
            Rectangle full = new(0, 0, viewport.Width, viewport.Height);
            spriteBatch.Draw(pixel, full, accentColor * alpha);
        }

        float chroma = ChromaticStrength * (alarmActive ? (0.6f + 0.4f * MathF.Sin(timeSeconds * 5.5f + Id)) : 0.4f);
        if (chroma > 0f)
        {
            int offset = (int)MathF.Round(chroma * 10f);
            float alpha = 0.06f + chroma * 0.25f;
            Rectangle full = new(0, 0, viewport.Width, viewport.Height);
            spriteBatch.Draw(pixel, new Rectangle(offset, 0, full.Width, full.Height), new Color(255, 80, 80) * alpha);
            spriteBatch.Draw(pixel, new Rectangle(-offset, 0, full.Width, full.Height), new Color(80, 120, 255) * alpha);
        }

        if (doorFade > 0f && DoorFadeStrength > 0f)
        {
            Rectangle full = new(0, 0, viewport.Width, viewport.Height);
            spriteBatch.Draw(pixel, full, Color.Black * MathHelper.Clamp(doorFade * DoorFadeStrength, 0f, 1f));
        }

        if (chapterFade > 0f && ChapterFadeStrength > 0f)
        {
            Rectangle full = new(0, 0, viewport.Width, viewport.Height);
            spriteBatch.Draw(pixel, full, Color.Black * MathHelper.Clamp(chapterFade * ChapterFadeStrength, 0f, 1f));
        }
    }
}
