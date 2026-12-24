using System;
using DeathReplay.Core;
using UnityEngine;

namespace DeathReplay.Recording;

/// <summary>Sits on the game's audio listener and copies everything the player hears. Never changes the sound.</summary>
internal sealed class ListenerTap : MonoBehaviour
{
    private volatile SoundTrack? _track;
    private int _sampleRate;
    private float[] _mono = Array.Empty<float>();

    public static ListenerTap? Attach(SoundTrack track)
    {
        AudioListener? listener = FindObjectOfType<AudioListener>();
        if (!listener)
        {
            return null;
        }

        ListenerTap tap = listener!.gameObject.AddComponent<ListenerTap>();
        tap._sampleRate = AudioSettings.outputSampleRate;
        tap._track = track;
        return tap;
    }

    // Runs on the audio thread: no Unity calls here.
    private void OnAudioFilterRead(float[] data, int channels)
    {
        SoundTrack? track = _track;
        if (track == null || channels <= 0)
        {
            return;
        }

        int count = data.Length / channels;
        if (_mono.Length < count)
        {
            _mono = new float[count];
        }

        for (int i = 0; i < count; i++)
        {
            float sum = 0f;
            for (int c = 0; c < channels; c++)
            {
                sum += data[(i * channels) + c];
            }

            _mono[i] = sum / channels;
        }

        track.Write(_mono, count, _sampleRate, Clock.Now);
    }
}
