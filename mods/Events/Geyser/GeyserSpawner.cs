using System.Collections.Generic;
using Events.Core;
using Photon.Pun;
using UnityEngine;

namespace Events.Geyser;

/// <summary>Spawns the thrown loot with the game's own valuable prefabs (host only; clients resolve them by resource path).</summary>
internal static class GeyserSpawner
{
    /// <summary>
    /// Valuable prefabs allowed on the current level: the tiny ones (light, easy to carry, survive a fall), plus the small
    /// ones if asked for or if the level has no tiny ones.
    /// </summary>
    public static List<PrefabRef> Candidates(bool includeSmall)
    {
        var tiny = new List<PrefabRef>();
        var small = new List<PrefabRef>();
        foreach (LevelValuables preset in RunManager.instance.levelCurrent.ValuablePresets)
        {
            tiny.AddRange(preset.tiny);
            small.AddRange(preset.small);
        }

        if (includeSmall || tiny.Count == 0)
        {
            tiny.AddRange(small);
        }

        return tiny;
    }

    public static EventLoot Spawn(PrefabRef prefab, Vector3 position, Launch launch, int value, float gravityScale)
    {
        GameObject go = SemiFunc.IsMultiplayer()
            ? PhotonNetwork.InstantiateRoomObject(prefab.ResourcePath, position, Quaternion.identity, 0)
            : Object.Instantiate(prefab.Prefab, position, Quaternion.identity);

        // Set before the game's own value roll runs (it is a coroutine on the host), so the supply is exact.
        var valuable = go.GetComponent<ValuableObject>();
        GameFields.SetValueOverride(valuable, value);

        var loot = go.AddComponent<EventLoot>();
        loot.Valuable = valuable;
        loot.Grab = go.GetComponentInChildren<PhysGrabObject>();
        loot.GravityScale = gravityScale;
        loot.PendingVelocity = new Vector3(launch.Vx, launch.Vy, launch.Vz);
        return loot;
    }
}
