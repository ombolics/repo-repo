using System;
using System.Reflection;
using HarmonyLib;
using Photon.Voice;
using ExoticEnemies.Core.Singing;
using UnityEngine;

namespace ExoticEnemies.Singing;

/// <summary>
/// Reads the local player's microphone. In a room it listens to the game's own voice stream, because opening the same device a
/// second time would disturb the voice chat. Where the game records nothing (menu, singleplayer) it records by itself.
/// Nothing is stored or sent anywhere.
/// </summary>
internal sealed class MicrophoneTap : IDisposable
{
    // Not public in the game; verified in 0.5.0. A renamed field only costs us the shared stream.
    private static readonly FieldInfo? LocalVoiceField = AccessTools.Field(typeof(PlayerVoiceChat), "localVoice");
    private static readonly FieldInfo? DeviceField = AccessTools.Field(typeof(SessionManager), "micDeviceCurrent");

    private readonly VoiceListener _listener = new();
    private LocalVoice? _voice;
    private AudioClip? _clip;
    private string? _device;
    private int _clipPosition;
    private float[] _clipSamples = Array.Empty<float>();

    /// <summary>Rate of the samples, 0 while there is no source.</summary>
    public int SampleRate { get; private set; }

    /// <summary>Whether voice can arrive. A device that is only busy right now counts as muted, not as missing.</summary>
    public MicrophoneState State { get; private set; } = MicrophoneState.Muted;

    /// <summary>Finds or changes the source. Call once per frame before <see cref="Read"/>.</summary>
    public void Refresh()
    {
        if (IsSwitchedOff())
        {
            Dispose();
            State = MicrophoneState.Missing;
            return;
        }

        LocalVoice? voice = GameVoice();
        if (!ReferenceEquals(voice, _voice))
        {
            Detach();
            if (voice != null)
            {
                StopRecording(gameTakesOver: true);
                Attach(voice);
            }
        }

        if (_voice != null)
        {
            State = _voice.TransmitEnabled ? MicrophoneState.Working : MicrophoneState.Muted;
        }
        else if (_clip == null)
        {
            StartRecording();
        }
    }

    /// <summary>Hands over the mono samples that arrived since the last call and returns how many there are.</summary>
    public int Read(ref float[] samples)
    {
        return _voice != null ? _listener.Take(ref samples) : ReadClip(ref samples);
    }

    public void Dispose()
    {
        Detach();
        StopRecording(gameTakesOver: false);
    }

    // In the game's settings an empty name is the default device, and null is "no microphone". Then we must not listen either.
    private static bool IsSwitchedOff()
    {
        return SessionManager.instance && DeviceField != null && DeviceField.GetValue(SessionManager.instance) == null;
    }

    private static LocalVoice? GameVoice()
    {
        PlayerVoiceChat? chat = PlayerVoiceChat.instance;
        return chat ? LocalVoiceField?.GetValue(chat) as LocalVoice : null;
    }

    private void Attach(LocalVoice voice)
    {
        switch (voice)
        {
            case LocalVoiceFramed<short> shorts:
                shorts.AddPostProcessor(_listener);
                break;
            case LocalVoiceFramed<float> floats:
                floats.AddPostProcessor(_listener);
                break;
            default:
                State = MicrophoneState.Missing;
                return;
        }

        _listener.Reset(Math.Max(1, voice.Info.Channels));
        _voice = voice;
        SampleRate = voice.Info.SamplingRate;
        Plugin.Log.LogInfo($"Listening to the game's voice stream ({SampleRate} Hz, {voice.Info.Channels} channel(s)).");
    }

    private void Detach()
    {
        switch (_voice)
        {
            case LocalVoiceFramed<short> shorts:
                shorts.RemoveProcessor(_listener);
                break;
            case LocalVoiceFramed<float> floats:
                floats.RemoveProcessor(_listener);
                break;
        }

        _voice = null;
        SampleRate = 0;
    }

    private void StartRecording()
    {
        string[] devices = Microphone.devices;
        SampleRate = 0;
        if (devices.Length == 0)
        {
            State = MicrophoneState.Missing;
            return;
        }

        string? chosen = SessionManager.instance ? DeviceField?.GetValue(SessionManager.instance) as string : null;
        _device = Array.IndexOf(devices, chosen) >= 0 ? chosen : null;
        if (Microphone.IsRecording(_device))
        {
            // Somebody else (the voice chat starting up, the settings menu) owns the device right now.
            State = MicrophoneState.Muted;
            return;
        }

        Microphone.GetDeviceCaps(_device, out int lowest, out int highest);
        int rate = highest == 0 ? 48000 : Mathf.Clamp(48000, lowest, highest);
        _clip = Microphone.Start(_device, true, 2, rate);
        if (_clip == null)
        {
            State = MicrophoneState.Missing;
            return;
        }

        _clipPosition = 0;
        SampleRate = _clip.frequency;
        State = MicrophoneState.Working;
        Plugin.Log.LogInfo($"Recording from '{_device ?? "default device"}' ({SampleRate} Hz).");
    }

    private void StopRecording(bool gameTakesOver)
    {
        if (_clip == null)
        {
            return;
        }

        // Ending the device would also end the recording of a voice chat that has just started on it.
        if (!gameTakesOver && GameVoice() == null)
        {
            Microphone.End(_device);
        }

        _clip = null;
        SampleRate = 0;
    }

    private int ReadClip(ref float[] samples)
    {
        if (_clip == null)
        {
            return 0;
        }

        int length = _clip.samples;
        int count = (Microphone.GetPosition(_device) - _clipPosition + length) % length;
        if (count == 0)
        {
            return 0;
        }

        // GetData wraps around the end of the looping clip by itself.
        int channels = _clip.channels;
        _clipSamples = new float[count * channels];
        _clip.GetData(_clipSamples, _clipPosition);
        _clipPosition = (_clipPosition + count) % length;
        if (samples.Length < count)
        {
            samples = new float[count];
        }

        for (int i = 0; i < count; i++)
        {
            samples[i] = _clipSamples[i * channels];
        }

        return count;
    }

    /// <summary>Copies what passes through the voice pipeline. Runs on Photon's thread and never changes the audio.</summary>
    private sealed class VoiceListener : IProcessor<short>, IProcessor<float>
    {
        private readonly object _sync = new();
        private readonly float[] _pending = new float[96000];
        private int _count;
        private int _channels = 1;

        public void Reset(int channels)
        {
            lock (_sync)
            {
                _channels = channels;
                _count = 0;
            }
        }

        public short[] Process(short[] buffer)
        {
            lock (_sync)
            {
                for (int i = 0; buffer != null && i < buffer.Length && _count < _pending.Length; i += _channels)
                {
                    _pending[_count++] = buffer[i] / 32768f;
                }
            }

            return buffer!;
        }

        public float[] Process(float[] buffer)
        {
            lock (_sync)
            {
                for (int i = 0; buffer != null && i < buffer.Length && _count < _pending.Length; i += _channels)
                {
                    _pending[_count++] = buffer[i];
                }
            }

            return buffer!;
        }

        public int Take(ref float[] samples)
        {
            lock (_sync)
            {
                if (samples.Length < _count)
                {
                    samples = new float[_count];
                }

                Array.Copy(_pending, samples, _count);
                int taken = _count;
                _count = 0;
                return taken;
            }
        }

        public void Dispose()
        {
        }
    }
}
