using Microsoft.Xna.Framework;
using SteamGame.Rendering;

namespace SteamGame.Audio;

internal readonly record struct ShaderAudioProfile(
    WaveformType AmbientWave,
    WaveformType MusicWave,
    float AmbientFrequency,
    float MusicFrequency,
    float HarmonicRatio,
    float NoiseLevel,
    float ReverbMix,
    float ReverbFeedback,
    float ReverbDelaySeconds);

internal static class ShaderAudioProfiles
{
    public static ShaderAudioProfile FromShader(ShaderProfile profile)
    {
        float luma = (profile.FogColor.R * 0.299f + profile.FogColor.G * 0.587f + profile.FogColor.B * 0.114f) / 255f;
        int id = profile.Id;

        WaveformType ambientWave = (id % 3) switch
        {
            0 => WaveformType.Sine,
            1 => WaveformType.Saw,
            _ => WaveformType.Sine
        };

        WaveformType musicWave = (id % 2) switch
        {
            0 => WaveformType.Sine,
            _ => WaveformType.Saw
        };

        float ambientFreq = 48f + id * 2.8f + luma * 36f;
        float musicFreq = 120f + id * 5.2f + luma * 90f;
        float harmonicRatio = 1.5f + (id % 4) * 0.05f + luma * 0.08f;
        float noise = MathHelper.Clamp(0.015f + profile.GrainStrength * 0.2f, 0.01f, 0.08f);
        float reverbMix = MathHelper.Clamp(0.12f + profile.FogAlpha * 0.4f + profile.VignetteStrength * 0.15f, 0.08f, 0.5f);
        float reverbFeedback = MathHelper.Clamp(0.18f + profile.VignetteStrength * 0.2f + profile.FogAlpha * 0.15f, 0.15f, 0.55f);
        float delay = MathHelper.Clamp(0.12f + profile.FogAlpha * 0.2f + (id % 4) * 0.02f, 0.1f, 0.32f);

        return new ShaderAudioProfile(
            ambientWave,
            musicWave,
            ambientFreq,
            musicFreq,
            harmonicRatio,
            noise,
            reverbMix,
            reverbFeedback,
            delay);
    }
}
