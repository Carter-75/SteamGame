using System;

namespace SteamGame.Audio;

internal sealed class AudioDelayLine
{
    private float[] _buffer;
    private int _index;

    public AudioDelayLine(int delaySamples)
    {
        _buffer = new float[Math.Max(1, delaySamples)];
    }

    public float Feedback { get; set; } = 0.25f;
    public float Mix { get; set; } = 0.2f;

    public void Reset(int delaySamples)
    {
        _buffer = new float[Math.Max(1, delaySamples)];
        _index = 0;
    }

    public float Process(float input)
    {
        float delayed = _buffer[_index];
        float output = input * (1f - Mix) + delayed * Mix;
        _buffer[_index] = input + delayed * Feedback;
        _index++;
        if (_index >= _buffer.Length)
        {
            _index = 0;
        }

        return output;
    }
}
