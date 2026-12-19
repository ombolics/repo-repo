using System.Collections.Generic;
using Events.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Events.Geyser;

/// <summary>Spawns the failure monsters from the game's own danger-level pools, around the squad (host only).</summary>
internal static class Punisher
{
    public static EnemySetup? Pick(int difficulty)
    {
        List<EnemySetup> pool = difficulty switch
        {
            3 => EnemyDirector.instance.enemiesDifficulty3,
            2 => EnemyDirector.instance.enemiesDifficulty2,
            _ => EnemyDirector.instance.enemiesDifficulty1,
        };

        // Fall back to a milder pool if the wanted one is empty on this level.
        for (int d = difficulty; d >= 1 && pool.Count == 0; d--)
        {
            pool = d == 2 ? EnemyDirector.instance.enemiesDifficulty2 : EnemyDirector.instance.enemiesDifficulty1;
        }

        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }

    /// <summary>A walkable point 12-20 m from <paramref name="around"/>, or null if the navmesh has none nearby.</summary>
    public static Vector3? SpawnPoint(Vector3 around)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(12f, 20f);
            var wanted = new Vector3(around.x + offset.x, around.y, around.z + offset.y);
            if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 6f, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        return null;
    }
}
