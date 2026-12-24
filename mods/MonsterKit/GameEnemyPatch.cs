using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MonsterKit;

/// <summary>
/// The two places where the game has to learn about our monsters: the start of a level, where it empties its prefab lists, and
/// the director's choice of the level's monsters. Applied by hand for the same reason as <see cref="EnemyDirectorPatch"/>.
/// </summary>
internal static class GameEnemyPatch
{
    private static readonly FieldInfo? Picked = AccessTools.Field(typeof(EnemyDirector), "enemyList");

    private static bool _failed;

    public static void Apply(string harmonyId)
    {
        var harmony = new Harmony(harmonyId);
        harmony.Patch(
            AccessTools.Method(typeof(LevelGenerator), "Start"),
            postfix: new HarmonyMethod(typeof(GameEnemyPatch), nameof(LevelStartPostfix)));
        harmony.Patch(
            AccessTools.Method(typeof(EnemyDirector), "PickEnemies"),
            prefix: new HarmonyMethod(typeof(GameEnemyPatch), nameof(PickEnemiesPrefix)));
    }

    // Every machine: the other players' games have to find the monster too when the host creates it.
    private static void LevelStartPostfix()
    {
        if (RunManager.instance == null)
        {
            return;
        }

        foreach (GameEnemyKind kind in GameEnemyKind.All)
        {
            kind.Register(); // handles its own errors
        }
    }

    // Host only, like everything the director does.
    private static void PickEnemiesPrefix(EnemyDirector __instance, List<EnemySetup> __0)
    {
        if (_failed)
        {
            return;
        }

        try
        {
            ICollection<EnemySetup> picked = Picked?.GetValue(__instance) as ICollection<EnemySetup> ?? Array.Empty<EnemySetup>();
            foreach (GameEnemyKind kind in GameEnemyKind.All)
            {
                kind.Offer(__instance, __0, picked);
            }
        }
        catch (Exception e)
        {
            _failed = true;
            MonsterHost.Log.LogError($"Our monsters are no longer offered to the game's director after an error: {e}");
        }
    }
}
