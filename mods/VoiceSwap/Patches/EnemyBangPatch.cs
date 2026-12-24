using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using VoiceSwap.Voices;

namespace VoiceSwap.Patches;

/// <summary>
/// A Banger that blows itself up plays only the explosion shared by everything that explodes; its death voice is for being
/// killed. If a pack replaces the death voice, it is played for the explosion too.
/// </summary>
[HarmonyPatch(typeof(EnemyBang))]
internal static class EnemyBangPatch
{
    private static bool _errorLogged;

    // Private in the game, so the name is a string here instead of nameof(...). Runs on every player's machine.
    [HarmonyPatch("ExplodeRPC")]
    [HarmonyPostfix]
    private static void ExplodePostfix(EnemyBang __instance)
    {
        if (!Plugin.Settings.Enabled.Value)
        {
            return;
        }

        try
        {
            bool replaced = VoicePacks.RulesFor(nameof(EnemyBangAnim)).Any(r => r.Rule.Field == nameof(EnemyBangAnim.soundDeathVO));
            EnemyBangAnim? anim = replaced ? __instance.anim : null;
            if (anim != null)
            {
                PlayDetached(anim.soundDeathVO, anim.enemy.CenterTransform.position);
            }
        }
        catch (Exception e)
        {
            if (!_errorLogged)
            {
                _errorLogged = true;
                Plugin.Log.LogError($"The Banger's explosion voice failed (logged once): {e}");
            }
        }
    }

    // The monster is switched off right after exploding, which would cut off a sound played on it. Without a source of its own
    // the game plays the sound on a separate object. As loud as the setting allows, to be heard over the explosion.
    private static void PlayDetached(Sound sound, Vector3 position)
    {
        AudioSource? own = sound.Source;
        sound.Source = null;
        try
        {
            float loudest = sound.Volume > 0f ? Mathf.Clamp01(Plugin.Settings.VoiceVolume.Value) / sound.Volume : 0f;
            sound.Play(position, loudest);
        }
        finally
        {
            sound.Source = own;
        }
    }
}
