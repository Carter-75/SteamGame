using System;

namespace SteamGame.Audio;

internal sealed class Oscillator
{
    private readonly Random _random;
    private float _phase;

    public Oscillator(WaveformType type, float frequency, int sampleRate)
    {
        Type = type;
        Frequency = frequency;
        SampleRate = sampleRate;
        _random = new Random();
    }

    public WaveformType Type { get; set; }
    public float Frequency { get; set; }
    public int SampleRate { get; }

    public float NextSample()
    {
        float sample = Type switch
        {
            WaveformType.Sine => MathF.Sin(_phase),
            WaveformType.Square => MathF.Sin(_phase) >= 0f ? 1f : -1f,
            WaveformType.Saw => (_phase / MathF.Tau) * 2f - 1f,
            WaveformType.Noise => (float)(_random.NextDouble() * 2.0 - 1.0),
            _ => 0f
        };

        float phaseIncrement = MathF.Tau * Frequency / SampleRate;
        _phase += phaseIncrement;
        if (_phase >= MathF.Tau)
        {
            _phase -= MathF.Tau;
        }

        return sample;
    }
}
