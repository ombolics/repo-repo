using System;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>Plays the computed <see cref="StructureSounds"/> through the game's own <c>Sound</c> class, like the decoy's.</summary>
internal sealed class StructureAudio
{
    private Sound? _unfold;
    private Sound _creak = null!;
    private Sound _collapse = null!;
    private Sound _ready = null!;
    private Sound _refuse = null!;

    private static float Volume => Plugin.Settings.StructureSoundVolume.Value;

    /// <summary>Computes the sounds ahead of time.</summary>
    public void Prepare()
    {
        if (_unfold == null)
        {
            Build();
        }
    }

    public void Unfold(Vector3 position) => Play(() => _unfold!.Play(position, Volume));

    /// <param name="position">Where.</param>
    /// <param name="danger">0 to 1: how close the end is.</param>
    public void Creak(Vector3 position, float danger) => Play(() => _creak.Play(position, Volume * Mathf.Lerp(0.55f, 1f, danger)));

    public void Collapse(Vector3 position) => Play(() => _collapse.Play(position, Volume));

    /// <summary>Only for the owner: the ability is back.</summary>
    public void Ready() => Play(() => _ready.Play(DecoyAudio.Ear(), Volume));

    /// <summary>Only for the owner: not now, or not here.</summary>
    public void Refuse() => Play(() => _refuse.Play(DecoyAudio.Ear(), Volume));

    private void Play(Action play)
    {
        if (AudioManager.instance == null || Volume <= 0f)
        {
            return;
        }

        if (_unfold == null)
        {
            Build();
        }

        play();
    }

    private void Build()
    {
        var creaks = new AudioClip[4];
        for (int i = 0; i < creaks.Length; i++)
        {
            creaks[i] = DecoyAudio.Clip("structure creak " + i, StructureSounds.Creak(40 + i));
        }

        _creak = DecoyAudio.Make(AudioManager.AudioType.Default, 0.6f, 0.08f, creaks);
        _collapse = DecoyAudio.Make(AudioManager.AudioType.HighFalloff, 0.9f, 0.05f,
            DecoyAudio.Clip("structure collapse 1", StructureSounds.Collapse(1)), DecoyAudio.Clip("structure collapse 2", StructureSounds.Collapse(2)));
        _ready = DecoyAudio.Make(AudioManager.AudioType.Global, 0.35f, 0f, DecoyAudio.Clip("structure ready", SoundLab.Ready()));
        _refuse = DecoyAudio.Make(AudioManager.AudioType.Global, 0.35f, 0f, DecoyAudio.Clip("structure refuse", SoundLab.Refuse()));
        _ready.SpatialBlend = _refuse.SpatialBlend = 0f;
        _unfold = DecoyAudio.Make(AudioManager.AudioType.HighFalloff, 0.8f, 0.05f, DecoyAudio.Clip("structure unfold", StructureSounds.Unfold(1)));
    }
}
