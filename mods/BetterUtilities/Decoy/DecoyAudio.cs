using System;
using BetterUtilities.Core.Decoy;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// Plays the computed sounds of <see cref="SoundLab"/> through the game's own <c>Sound</c> class, so they go through its mixer,
/// distance falloff and wall muffling like everything else in the level.
/// </summary>
internal sealed class DecoyAudio : DecoyBody.IDecoySounds
{
    private const int Babbles = 6;

    private Sound? _throw;
    private Sound _clank = null!;
    private Sound _windUp = null!;
    private Sound _babble = null!;
    private Sound _break = null!;
    private Sound _ready = null!;
    private Sound _refuse = null!;

    private static float Volume => Plugin.Settings.DecoySoundVolume.Value;

    public void Throw(Vector3 position) => Play(() => _throw!.Play(position, Volume));

    public void Clank(Vector3 position, float strength) => Play(() => _clank.Play(position, Volume * Mathf.Lerp(0.3f, 1f, strength)));

    public void WindUp(Transform decoy) => Play(() => _windUp.Play(decoy, Volume));

    public float Babble(Transform decoy)
    {
        AudioSource? source = Play(() => _babble.Play(decoy, Volume));
        return source != null && source.clip != null ? source.clip.length / Mathf.Max(0.1f, source.pitch) : 0.8f;
    }

    public void Break(Vector3 position) => Play(() => _break.Play(position, Volume));

    /// <summary>Only for the owner: the ability is back.</summary>
    public void Ready() => Play(() => _ready.Play(Ear(), Volume));

    /// <summary>Only for the owner: not yet.</summary>
    public void Refuse() => Play(() => _refuse.Play(Ear(), Volume));

    internal static Vector3 Ear() => GameDirector.instance.MainCamera.transform.position;

    private AudioSource? Play(Func<AudioSource?> play)
    {
        if (AudioManager.instance == null || Volume <= 0f)
        {
            return null;
        }

        if (_throw == null)
        {
            Build();
        }

        return play();
    }

    private void Build()
    {
        var babbles = new AudioClip[Babbles];
        for (int i = 0; i < Babbles; i++)
        {
            babbles[i] = Clip("babble " + i, SoundLab.Babble(100 + i));
        }

        _clank = Make(AudioManager.AudioType.MaterialImpact, 0.7f, 0.12f, Clip("clank 1", SoundLab.Clank(1)), Clip("clank 2", SoundLab.Clank(2)));
        _windUp = Make(AudioManager.AudioType.Default, 0.6f, 0.05f, Clip("wind up", SoundLab.WindUp(1)));
        _babble = Make(AudioManager.AudioType.HighFalloff, 0.8f, 0.08f, babbles);
        _break = Make(AudioManager.AudioType.HighFalloff, 0.9f, 0.06f, Clip("break 1", SoundLab.Break(1)), Clip("break 2", SoundLab.Break(2)));
        _ready = Make(AudioManager.AudioType.Global, 0.35f, 0f, Clip("ready", SoundLab.Ready()));
        _refuse = Make(AudioManager.AudioType.Global, 0.35f, 0f, Clip("refuse", SoundLab.Refuse()));
        _ready.SpatialBlend = _refuse.SpatialBlend = 0f;
        _throw = Make(AudioManager.AudioType.Default, 0.6f, 0.08f, Clip("throw", SoundLab.Throw(1)));
    }

    internal static Sound Make(AudioManager.AudioType type, float volume, float pitchRandom, params AudioClip[] clips) => new()
    {
        Sounds = clips,
        Type = type,
        Volume = volume,
        VolumeRandom = 0f,
        PitchRandom = pitchRandom,
    };

    internal static AudioClip Clip(string name, float[] samples)
    {
        AudioClip clip = AudioClip.Create("Decoy " + name, samples.Length, 1, SoundLab.SampleRate, false);
        clip.SetData(samples, 0);
        clip.hideFlags = HideFlags.HideAndDontSave;
        return clip;
    }
}
