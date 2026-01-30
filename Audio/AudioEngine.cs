using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using SteamGame.Gameplay;
using SteamGame.Rendering;

namespace SteamGame.Audio;

public sealed class AudioEngine : IDisposable
{
    private readonly DynamicSoundEffectInstance _instance;
    private readonly short[] _pcmBuffer;
    private readonly byte[] _byteBuffer;
    private readonly float[] _mixBuffer;
    private readonly List<SynthVoice> _sfxVoices = new();
    private readonly Oscillator _ambientTone;
    private readonly Oscillator _musicTone;
    private readonly Oscillator _musicHarmonic;
    private readonly Oscillator _ambientNoise;
    private readonly AudioDelayLine _reverb;
    private float _ambientVolume;
    private float _musicVolume;
    private float _sfxVolume;
    private float _ambientUserVolume;
    private float _musicUserVolume;
    private float _sfxUserVolume;
    private float _masterVolume;
    private float _ambientNoiseLevel;
    private float _targetAmbientVolume;
    private float _targetMusicVolume;
    private float _targetAmbientNoiseLevel;
    private float _targetMusicFrequency;
    private float _targetHarmonicFrequency;
    private float _targetReverbMix;
    private float _targetReverbFeedback;
    private int _targetReverbDelaySamples;
    private bool _deviceFailed;
    private bool _muted;
    private int _lastShaderId = -1;
    private float _shaderTransition;
    private float _checkpointBoost;
    private ShaderAudioProfile _shaderProfile;
    private float _reverbResetCooldown;
    private float _musicStepTimer;
    private int _musicStepIndex;
    private readonly int[] _musicIntervals = { 0, 3, 5, 7, 10, 12, 7, 5 };

    public AudioEngine(int sampleRate = 44100, int bufferSamples = 1024)
    {
        SampleRate = sampleRate;
        BufferSamples = bufferSamples;
        _instance = new DynamicSoundEffectInstance(sampleRate, AudioChannels.Mono);
        _pcmBuffer = new short[bufferSamples];
        _byteBuffer = new byte[bufferSamples * sizeof(short)];
        _mixBuffer = new float[bufferSamples];
        _ambientTone = new Oscillator(WaveformType.Sine, 70f, sampleRate);
        _musicTone = new Oscillator(WaveformType.Saw, 180f, sampleRate);
        _musicHarmonic = new Oscillator(WaveformType.Sine, 360f, sampleRate);
        _ambientNoise = new Oscillator(WaveformType.Noise, 0f, sampleRate);
        _reverbDelaySamples = (int)(sampleRate * 0.18f);
        _reverb = new AudioDelayLine(_reverbDelaySamples);
        _ambientVolume = 0.2f;
        _musicVolume = 0.25f;
        _sfxVolume = 0.8f;
        _ambientUserVolume = 0.7f;
        _musicUserVolume = 0.7f;
        _sfxUserVolume = 0.8f;
        _masterVolume = 0.8f;
        _ambientNoiseLevel = 0.06f;
        _targetReverbDelaySamples = _reverbDelaySamples;
        TryStart();
    }

    public int SampleRate { get; }
    public int BufferSamples { get; }
    public bool IsMuted => _muted;
    public bool IsDeviceFailed => _deviceFailed;

    public void SetMuted(bool muted)
    {
        _muted = muted;
    }

    public void Update(float deltaSeconds, ZoneId zone, int compliance, float masterVolume)
    {
        if (_deviceFailed)
        {
            return;
        }

        _masterVolume = MathHelper.Clamp(masterVolume, 0f, 1f);
        UpdateModulation(zone, compliance, ShaderLibrary.DefaultId, deltaSeconds);

        if (_instance.State != SoundState.Playing)
        {
            TryStart();
        }

        SubmitBuffers();
    }

    public void Update(float deltaSeconds, ZoneId zone, int compliance, int shaderId, float masterVolume, float ambientVolume, float musicVolume, float sfxVolume)
    {
        if (_deviceFailed)
        {
            return;
        }

        _masterVolume = MathHelper.Clamp(masterVolume, 0f, 1f);
        _ambientUserVolume = MathHelper.Clamp(ambientVolume, 0f, 1f);
        _musicUserVolume = MathHelper.Clamp(musicVolume, 0f, 1f);
        _sfxUserVolume = MathHelper.Clamp(sfxVolume, 0f, 1f);
        UpdateModulation(zone, compliance, shaderId, deltaSeconds);

        if (_instance.State != SoundState.Playing)
        {
            TryStart();
        }

        SubmitBuffers();
    }

    public void PlaySfx(WaveformType type, float frequency, float durationSeconds, float volume)
    {
        if (_deviceFailed)
        {
            return;
        }

        _sfxVoices.Add(new SynthVoice(type, frequency, SampleRate, durationSeconds, volume));
    }

    public void TriggerCheckpointTransition()
    {
        if (_deviceFailed)
        {
            return;
        }

        _checkpointBoost = 1f;
        float baseFreq = _shaderProfile.MusicFrequency;
        float volume = 0.35f;
        PlaySfx(_shaderProfile.MusicWave, baseFreq, 0.12f, volume);
        PlaySfx(_shaderProfile.MusicWave, baseFreq * 1.26f, 0.16f, volume * 0.9f);
        PlaySfx(_shaderProfile.MusicWave, baseFreq * 1.5f, 0.18f, volume * 0.85f);
    }

    public void TriggerEndingStinger(EndingType ending)
    {
        if (_deviceFailed)
        {
            return;
        }

        float baseFreq = ending switch
        {
            EndingType.Integration => 220f,
            EndingType.Escape => 260f,
            EndingType.Collapse => 180f,
            _ => 220f
        };

        WaveformType wave = ending switch
        {
            EndingType.Integration => WaveformType.Sine,
            EndingType.Escape => WaveformType.Saw,
            EndingType.Collapse => WaveformType.Square,
            _ => WaveformType.Sine
        };

        float volume = 0.45f;
        float third = ending == EndingType.Collapse ? 1.19f : 1.26f;
        float fifth = ending == EndingType.Escape ? 1.55f : 1.5f;

        PlaySfx(wave, baseFreq, 0.2f, volume);
        PlaySfx(wave, baseFreq * third, 0.3f, volume * 0.85f);
        PlaySfx(wave, baseFreq * fifth, 0.4f, volume * 0.7f);
        PlaySfx(wave, baseFreq * 2f, 0.15f, volume * 0.5f);
    }

    public void Dispose()
    {
        _instance.Dispose();
    }

    private void SubmitBuffers()
    {
        try
        {
            while (_instance.PendingBufferCount < 2)
            {
                FillBuffer();
                Buffer.BlockCopy(_pcmBuffer, 0, _byteBuffer, 0, _byteBuffer.Length);
                _instance.SubmitBuffer(_byteBuffer);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Audio] Device failure: {ex.Message}");
            _deviceFailed = true;
            _muted = true;
            _instance.Stop();
        }
    }

    private void FillBuffer()
    {
        Array.Clear(_mixBuffer, 0, _mixBuffer.Length);

        for (int i = 0; i < _mixBuffer.Length; i++)
        {
            float sample = 0f;
            float ambientMix = _ambientVolume * _ambientUserVolume;
            float musicMix = _musicVolume * _musicUserVolume;
            float sfxMix = _sfxVolume * _sfxUserVolume;

            sample += (_ambientTone.NextSample() * ambientMix) + (_ambientNoise.NextSample() * _ambientNoiseLevel * ambientMix);
            sample += (_musicTone.NextSample() * musicMix) + (_musicHarmonic.NextSample() * musicMix * 0.45f);

            if (_sfxVoices.Count > 0)
            {
                for (int v = _sfxVoices.Count - 1; v >= 0; v--)
                {
                    SynthVoice voice = _sfxVoices[v];
                    sample += voice.NextSample() * sfxMix;
                    if (voice.IsFinished)
                    {
                        _sfxVoices.RemoveAt(v);
                    }
                }
            }

            sample = _reverb.Process(sample);
            if (_muted)
            {
                sample = 0f;
            }
            else
            {
                sample *= _masterVolume;
            }

            sample = SoftClip(sample);
            _mixBuffer[i] = sample;
        }

        for (int i = 0; i < _mixBuffer.Length; i++)
        {
            _pcmBuffer[i] = (short)(_mixBuffer[i] * short.MaxValue);
        }
    }

    private void TryStart()
    {
        try
        {
            _instance.Play();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Audio] Failed to start audio device: {ex.Message}");
            _deviceFailed = true;
            _muted = true;
        }
    }

    private void UpdateModulation(ZoneId zone, int compliance, int shaderId, float deltaSeconds)
    {
        if (shaderId != _lastShaderId)
        {
            _shaderTransition = 1f;
            _lastShaderId = shaderId;
            _musicStepTimer = 0f;
            _musicStepIndex = 0;
        }

        _shaderTransition = MathF.Max(0f, _shaderTransition - deltaSeconds * 0.6f);
        if (_checkpointBoost > 0f)
        {
            _checkpointBoost = MathF.Max(0f, _checkpointBoost - deltaSeconds * 0.8f);
        }
        if (_reverbResetCooldown > 0f)
        {
            _reverbResetCooldown = MathF.Max(0f, _reverbResetCooldown - deltaSeconds);
        }

        ShaderProfile shader = ShaderLibrary.Get(shaderId);
        _shaderProfile = ShaderAudioProfiles.FromShader(shader);
        _ambientTone.Type = _shaderProfile.AmbientWave;
        _musicTone.Type = _shaderProfile.MusicWave;
        _ambientNoise.Type = WaveformType.Noise;

        float complianceFactor = MathHelper.Clamp((compliance + 10f) / 20f, 0f, 1f);
        float baseMood;
        float baseAmbient;
        float baseMusic;
        float baseNoise;
        float baseMusicFreq;
        float baseHarmonic;
        float baseReverbMix;
        float baseReverbFeedback;
        float baseReverbDelaySeconds;

        switch (zone)
        {
            case ZoneId.DormantMorning:
                baseMood = 0.25f;
                baseAmbient = 0.32f;
                baseMusic = 0.24f;
                baseNoise = 0.06f;
                baseMusicFreq = 150f;
                baseHarmonic = 300f;
                baseReverbMix = 0.18f;
                baseReverbFeedback = 0.22f;
                baseReverbDelaySeconds = 0.16f;
                break;
            case ZoneId.ActiveMidday:
                baseMood = 0.48f;
                baseAmbient = 0.25f;
                baseMusic = 0.33f;
                baseNoise = 0.05f;
                baseMusicFreq = 220f;
                baseHarmonic = 330f;
                baseReverbMix = 0.14f;
                baseReverbFeedback = 0.2f;
                baseReverbDelaySeconds = 0.14f;
                break;
            case ZoneId.CollapseEvening:
                baseMood = 0.78f;
                baseAmbient = 0.45f;
                baseMusic = 0.38f;
                baseNoise = 0.12f;
                baseMusicFreq = 180f;
                baseHarmonic = 360f;
                baseReverbMix = 0.3f;
                baseReverbFeedback = 0.28f;
                baseReverbDelaySeconds = 0.22f;
                break;
            case ZoneId.FinalNight:
                baseMood = 0.35f;
                baseAmbient = 0.3f;
                baseMusic = 0.3f;
                baseNoise = 0.09f;
                baseMusicFreq = 140f;
                baseHarmonic = 280f;
                baseReverbMix = 0.26f;
                baseReverbFeedback = 0.25f;
                baseReverbDelaySeconds = 0.24f;
                break;
            default:
                baseMood = 0.4f;
                baseAmbient = 0.3f;
                baseMusic = 0.3f;
                baseNoise = 0.08f;
                baseMusicFreq = 180f;
                baseHarmonic = 300f;
                baseReverbMix = 0.2f;
                baseReverbFeedback = 0.24f;
                baseReverbDelaySeconds = 0.18f;
                break;
        }

        float mood = MathHelper.Clamp(baseMood + (complianceFactor - 0.5f) * 0.3f, 0.1f, 0.9f);
        _targetAmbientVolume = baseAmbient * (1.05f - mood * 0.35f);
        _targetMusicVolume = baseMusic * (0.75f + mood * 0.6f);
        _targetAmbientNoiseLevel = baseNoise * (0.6f + (1f - complianceFactor) * 0.5f);
        _targetMusicFrequency = baseMusicFreq * (0.85f + mood * 0.35f);
        _targetHarmonicFrequency = baseHarmonic * (0.9f + complianceFactor * 0.2f);
        _targetReverbMix = baseReverbMix * (0.8f + mood * 0.5f);
        _targetReverbFeedback = baseReverbFeedback * (0.9f + (1f - complianceFactor) * 0.3f);
        _targetReverbDelaySamples = (int)(SampleRate * baseReverbDelaySeconds * (0.9f + mood * 0.3f));

        _targetAmbientVolume *= (0.7f + _shaderProfile.AmbientFrequency / 220f) * (0.9f - mood * 0.1f);
        _targetMusicVolume *= (0.8f + _shaderProfile.MusicFrequency / 260f) * (0.9f + mood * 0.1f);
        _targetAmbientNoiseLevel = MathHelper.Lerp(_targetAmbientNoiseLevel, _shaderProfile.NoiseLevel, 0.35f);
        _targetMusicFrequency = MathHelper.Lerp(_targetMusicFrequency, _shaderProfile.MusicFrequency, 0.5f);
        _targetHarmonicFrequency = MathHelper.Lerp(_targetHarmonicFrequency, _shaderProfile.MusicFrequency * _shaderProfile.HarmonicRatio, 0.5f);
        _targetReverbMix = MathHelper.Lerp(_targetReverbMix, _shaderProfile.ReverbMix, 0.5f);
        _targetReverbFeedback = MathHelper.Lerp(_targetReverbFeedback, _shaderProfile.ReverbFeedback, 0.5f);
        _targetReverbDelaySamples = (int)MathHelper.Lerp(_targetReverbDelaySamples, SampleRate * _shaderProfile.ReverbDelaySeconds, 0.5f);

        if (_checkpointBoost > 0f)
        {
            _targetMusicVolume *= 1f + _checkpointBoost * 0.35f;
            _targetReverbMix = MathHelper.Clamp(_targetReverbMix + _checkpointBoost * 0.08f, 0.1f, 0.6f);
        }

        float beatSeconds = MathHelper.Lerp(0.52f, 0.34f, mood);
        _musicStepTimer += deltaSeconds;
        if (_musicStepTimer >= beatSeconds)
        {
            _musicStepTimer -= beatSeconds;
            _musicStepIndex = (_musicStepIndex + 1) % _musicIntervals.Length;
        }

        float interval = _musicIntervals[_musicStepIndex] / 12f;
        float sequenced = _targetMusicFrequency * MathF.Pow(2f, interval);
        _targetMusicFrequency = MathHelper.Lerp(_targetMusicFrequency, sequenced, 0.6f);

        float speed = MathHelper.Lerp(1.1f, 2.8f, 1f - _shaderTransition);
        float lerp = 1f - MathF.Exp(-deltaSeconds * speed);
        _ambientVolume = MathHelper.Lerp(_ambientVolume, _targetAmbientVolume, lerp);
        _musicVolume = MathHelper.Lerp(_musicVolume, _targetMusicVolume, lerp);
        _ambientNoiseLevel = MathHelper.Lerp(_ambientNoiseLevel, _targetAmbientNoiseLevel, lerp);
        _musicTone.Frequency = MathHelper.Lerp(_musicTone.Frequency, _targetMusicFrequency, lerp);
        _musicHarmonic.Frequency = MathHelper.Lerp(_musicHarmonic.Frequency, _targetHarmonicFrequency, lerp);
        _ambientTone.Frequency = MathHelper.Lerp(_ambientTone.Frequency, _shaderProfile.AmbientFrequency, lerp);
        _reverb.Mix = MathHelper.Lerp(_reverb.Mix, _targetReverbMix, lerp);
        _reverb.Feedback = MathHelper.Lerp(_reverb.Feedback, _targetReverbFeedback, lerp);

        _targetReverbDelaySamples = Math.Max(1, _targetReverbDelaySamples);
        int delayDiff = Math.Abs(_targetReverbDelaySamples - _reverbDelaySamples);
        if (delayDiff > 32 && _reverbResetCooldown <= 0f)
        {
            _reverbDelaySamples = _targetReverbDelaySamples;
            _reverb.Reset(_reverbDelaySamples);
            _reverbResetCooldown = 0.4f;
        }
    }

    private int _reverbDelaySamples;

    private static float SoftClip(float value)
    {
        float x = MathHelper.Clamp(value, -1.5f, 1.5f);
        return x / (1f + MathF.Abs(x));
    }
}
