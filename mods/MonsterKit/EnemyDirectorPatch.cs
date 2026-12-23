using System;
using HarmonyLib;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Everything noisy in the game (gunshots, impacts, explosions, doors, voices) ends up in <c>SetInvestigate</c>. Applied by hand
/// and not marked with Harmony attributes: mods that patch "everything in my assembly" would otherwise apply it a second time.
/// </summary>
internal static class EnemyDirectorPatch
{
    private static bool _failed;

    public static void Apply(string harmonyId)
    {
        new Harmony(harmonyId).Patch(
            AccessTools.Method(typeof(EnemyDirector), nameof(EnemyDirector.SetInvestigate)),
            postfix: new HarmonyMethod(typeof(EnemyDirectorPatch), nameof(SetInvestigatePostfix)));
    }

    private static void SetInvestigatePostfix(Vector3 position, float radius, bool pathfindOnly)
    {
        // "Pathfind only" calls are not noises: the director uses them to herd its monsters around.
        if (_failed || pathfindOnly)
        {
            return;
        }

        try
        {
            MonsterNoise.Raise(position, radius);
        }
        catch (Exception e)
        {
            _failed = true;
            MonsterHost.Log.LogError($"The monsters' hearing stopped after an error: {e}");
        }
    }
}
