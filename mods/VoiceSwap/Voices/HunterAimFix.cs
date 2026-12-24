using UnityEngine;
using VoiceSwap.Config;

namespace VoiceSwap.Voices;

/// <summary>
/// The Huntsman is the one enemy whose slot cannot be swapped by replacing <c>Sound.Sounds</c> alone:
/// <c>EnemyHunterAnim.AimStart()</c> rewrites <c>soundAimStart.Sounds[0]</c> from two clip arrays on every call. For that
/// one slot the arrays are replaced too (the global array must stay at least as long as the spatial one).
/// </summary>
internal static class HunterAimFix
{
    public static void Apply(EnemyHunterAnim anim, AudioClip[] voice, AimGlobalMode mode, float volume)
    {
        var original = anim.aimStartGlobalClips;
        anim.aimStartClips = voice;
        anim.aimStartGlobalClips = BuildGlobalClips(voice, original, mode);

        if (mode == AimGlobalMode.Silent || original == null || original.Length == 0)
        {
            anim.soundAimStartGlobal.Volume = 0f;
        }
        else if (mode == AimGlobalMode.Voice)
        {
            anim.soundAimStartGlobal.Volume = Mathf.Clamp01(anim.soundAimStartGlobal.Volume * volume);
        }
    }

    private static AudioClip[] BuildGlobalClips(AudioClip[] voice, AudioClip[]? original, AimGlobalMode mode)
    {
        if (mode == AimGlobalMode.Voice || original == null || original.Length == 0)
        {
            return voice;
        }

        var result = new AudioClip[voice.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = original[i % original.Length];
        }

        return result;
    }
}
