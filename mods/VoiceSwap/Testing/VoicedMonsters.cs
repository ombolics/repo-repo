using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using VoiceSwap.Voices;

namespace VoiceSwap.Testing;

/// <summary>Finds the monsters whose voice a loaded pack replaces, and calls them up near the local player (host only).</summary>
internal static class VoicedMonsters
{
    private const float MinDistance = 5f;

    // Not public in the real game assembly, so looked up by name.
    private static readonly FieldInfo? SpawnTarget = AccessTools.Field(typeof(LevelGenerator), "EnemiesSpawnTarget");
    private static readonly FieldInfo? FirstSpawnPoint = AccessTools.Field(typeof(EnemyParent), "firstSpawnPoint");

    /// <summary>Display name to setup, for every monster in the game's pools that a rule applies to.</summary>
    public static Dictionary<string, EnemySetup> Find()
    {
        var found = new Dictionary<string, EnemySetup>(StringComparer.Ordinal);
        EnemyDirector director = EnemyDirector.instance;
        foreach (EnemySetup setup in director.enemiesDifficulty1.Concat(director.enemiesDifficulty2).Concat(director.enemiesDifficulty3))
        {
            if (setup == null)
            {
                continue;
            }

            foreach (PrefabRef part in setup.spawnObjects)
            {
                GameObject? prefab = part?.Prefab;
                EnemyParent? parent = prefab != null ? prefab.GetComponent<EnemyParent>() : null;

                // A monster can come in several setups (alone, in groups); the smallest one is enough to hear it.
                if (parent != null && HasVoice(prefab!)
                    && (!found.TryGetValue(parent.enemyName, out EnemySetup known) || setup.spawnObjects.Count < known.spawnObjects.Count))
                {
                    found[parent.enemyName] = setup;
                }
            }
        }

        return found;
    }

    /// <summary>Spawns the monster; the game shows it 2 to 5 seconds later, at the level point chosen here.</summary>
    /// <returns>False if there is no place for it.</returns>
    public static bool Spawn(EnemySetup setup)
    {
        LevelGenerator level = LevelGenerator.Instance;
        Vector3 player = PlayerAvatar.instance.transform.position;
        LevelPoint? point = level.LevelPathPoints
            .Where(p => p != null && !p.Truck && Vector3.Distance(p.transform.position, player) >= MinDistance)
            .OrderBy(p => Vector3.Distance(p.transform.position, player))
            .FirstOrDefault();
        if (point == null)
        {
            return false;
        }

        var before = new HashSet<EnemyParent>(AllMonsters());
        object? target = SpawnTarget?.GetValue(level);
        level.EnemySpawn(setup, point.transform.position);

        // EnemySpawn raises this counter, but it is only met by monsters of the loading phase. Left raised, the new monster is
        // never told about the players and stays blind.
        if (target != null)
        {
            SpawnTarget!.SetValue(level, target);
        }

        // Otherwise it would first appear at the far end of the level.
        foreach (EnemyParent parent in AllMonsters())
        {
            if (!before.Contains(parent))
            {
                FirstSpawnPoint?.SetValue(parent, point);
            }
        }

        return true;
    }

    private static EnemyParent[] AllMonsters() =>
        UnityEngine.Object.FindObjectsByType<EnemyParent>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    private static bool HasVoice(GameObject prefab) =>
        prefab.GetComponentsInChildren<MonoBehaviour>(true).Any(b => b != null && VoicePacks.RulesFor(b.GetType().Name).Count > 0);
}
