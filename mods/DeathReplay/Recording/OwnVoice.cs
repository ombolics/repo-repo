using System;
using DeathReplay.Core;
using Photon.Voice;
using UnityEngine;

namespace DeathReplay.Recording;

/// <summary>
/// Copies the local player's microphone, which the player does not hear in the game. In a room it listens to the game's own
/// voice stream, because opening the device twice would disturb the voice chat; in singleplayer it records by itself.
/// (Same approach as the Caroler's MicrophoneTap in ExoticEnemies.)
/// </summary>
internal sealed class OwnVoice : IDisposable
{
    private readonly SoundTrack _track;
    private readonly StreamCopy _copy;

    private LocalVoice? _voice;
    private AudioClip? _clip;
    private string? _device;
    private int _position;
    private float _retryIn;

    public OwnVoice(SoundTrack track)
    {
        _track = track;
        _copy = new StreamCopy(track);
    }

    /// <summary>Call once per frame while recording.</summary>
    public void Update()
    {
        if (GameFields.Microphone() == null)
        {
            Dispose(); // switched off in the game's settings, so do not listen either
            return;
        }

        LocalVoice? voice = GameFields.LocalVoice();
        if (!ReferenceEquals(voice, _voice))
        {
            Detach();
            if (voice != null)
            {
                _clip = null; // the voice chat owns the device from now on
                Attach(voice);
            }
        }

        if (_voice == null)
        {
            ReadDevice();
        }
    }

    public void Dispose()
    {
        Detach();
        if (_clip != null && GameFields.LocalVoice() == null)
        {
            Microphone.End(_device);
        }

        _clip = null;
    }

    private void Attach(LocalVoice voice)
    {
        _copy.Reset(voice.Info.SamplingRate, Math.Max(1, voice.Info.Channels));
        switch (voice)
        {
            case LocalVoiceFramed<short> shorts:
                shorts.AddPostProcessor(_copy);
                break;
            case LocalVoiceFramed<float> floats:
                floats.AddPostProcessor(_copy);
                break;
        }

        _voice = voice;
    }

    private void Detach()
    {
        switch (_voice)
        {
            case LocalVoiceFramed<short> shorts:
                shorts.RemoveProcessor(_copy);
                break;
            case LocalVoiceFramed<float> floats:
                floats.RemoveProcessor(_copy);
                break;
        }

        _voice = null;
    }

    private void ReadDevice()
    {
        if (_clip == null)
        {
            _retryIn -= Time.unscaledDeltaTime;
            if (_retryIn <= 0f)
            {
                _retryIn = 1f;
                OpenDevice();
            }

            return;
        }

        int length = _clip.samples;
        int count = (Microphone.GetPosition(_device) - _position + length) % length;
        if (count == 0)
        {
            return;
        }

        // GetData wraps around the end of the looping clip by itself.
        int channels = _clip.channels;
        var samples = new float[count * channels];
        _clip.GetData(samples, _position);
        _position = (_position + count) % length;
        for (int i = 1; i < count; i++)
        {
            samples[i] = samples[i * channels];
        }

        _track.Write(samples, count, _clip.frequency, Clock.Now);
    }

    private void OpenDevice()
    {
        string[] devices = Microphone.devices;
        string? chosen = GameFields.Microphone();
        _device = Array.IndexOf(devices, chosen) >= 0 ? chosen : null;
        if (devices.Length == 0 || Microphone.IsRecording(_device))
        {
            return; // no microphone, or somebody else is using it right now
        }

        Microphone.GetDeviceCaps(_device, out int lowest, out int highest);
        _clip = Microphone.Start(_device, true, 2, highest == 0 ? 48000 : Mathf.Clamp(48000, lowest, highest));
        _position = 0;
    }

    /// <summary>Passes the voice stream on unchanged and copies it. Runs on Photon's thread.</summary>
    private sealed class StreamCopy : IProcessor<short>, IProcessor<float>
    {
        private readonly SoundTrack _track;
        private float[] _mono = Array.Empty<float>();
        private int _rate;
        private int _channels = 1;

        public StreamCopy(SoundTrack track)
        {
            _track = track;
        }

        public void Reset(int rate, int channels)
        {
            _rate = rate;
            _channels = channels;
        }

        public short[] Process(short[] buffer)
        {
            int count = Prepare(buffer?.Length ?? 0);
            for (int i = 0; i < count; i++)
            {
                _mono[i] = buffer![i * _channels] / 32768f;
            }

            _track.Write(_mono, count, _rate, Clock.Now);
            return buffer!;
        }

        public float[] Process(float[] buffer)
        {
            int count = Prepare(buffer?.Length ?? 0);
            for (int i = 0; i < count; i++)
            {
                _mono[i] = buffer![i * _channels];
            }

            _track.Write(_mono, count, _rate, Clock.Now);
            return buffer!;
        }

        public void Dispose()
        {
        }

        private int Prepare(int length)
        {
            int count = length / _channels;
            if (_mono.Length < count)
            {
                _mono = new float[count];
            }

            return count;
        }
    }
}
