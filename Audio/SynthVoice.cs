using System;

namespace SteamGame.Audio;

internal sealed class SynthVoice
{
    private readonly Oscillator _oscillator;
    private readonly float _durationSeconds;
    private readonly float _attackSeconds;
    private readonly float _releaseSeconds;
    private readonly int _sampleRate;
    private float _ageSeconds;

    public SynthVoice(WaveformType type, float frequency, int sampleRate, float durationSeconds, float volume)
    {
        _oscillator = new Oscillator(type, frequency, sampleRate);
        _durationSeconds = MathF.Max(0.02f, durationSeconds);
        _attackSeconds = 0.01f;
        _releaseSeconds = MathF.Min(0.12f, _durationSeconds * 0.5f);
        _sampleRate = sampleRate;
        Volume = MathF.Max(0f, volume);
    }

    public float Volume { get; set; }

    public bool IsFinished => _ageSeconds >= _durationSeconds + _releaseSeconds;

    public float NextSample()
    {
        float sample = _oscillator.NextSample();
        float envelope = GetEnvelope();
        _ageSeconds += 1f / _sampleRate;
        return sample * Volume * envelope;
    }

    private float GetEnvelope()
    {
        if (_ageSeconds < _attackSeconds)
        {
            return _ageSeconds / _attackSeconds;
        }

        float sustainTime = _durationSeconds - _releaseSeconds;
        if (_ageSeconds < sustainTime)
        {
            return 1f;
        }

        float releaseProgress = (_ageSeconds - sustainTime) / _releaseSeconds;
        return MathF.Max(0f, 1f - releaseProgress);
    }
}
