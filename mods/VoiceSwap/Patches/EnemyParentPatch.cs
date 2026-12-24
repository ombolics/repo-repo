using System;
using HarmonyLib;
using VoiceSwap.Voices;

namespace VoiceSwap.Patches;

/// <summary>Every enemy has an <c>EnemyParent</c> root: apply the active voice rules once, when it comes into existence.</summary>
[HarmonyPatch(typeof(EnemyParent))]
internal static class EnemyParentPatch
{
    // Awake is private in the game, so the name is a string here instead of nameof(...).
    [HarmonyPatch("Awake")]
    [HarmonyPostfix]
    private static void AwakePostfix(EnemyParent __instance)
    {
        if (!Plugin.Settings.Enabled.Value)
        {
            return;
        }

        try
        {
            SoundApplier.ApplyTo(__instance.gameObject);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Voice swap failed for '{__instance.name}' (it keeps vanilla sounds): {e}");
        }
    }
}
