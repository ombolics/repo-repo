using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

namespace MonsterKit;

/// <summary>Leaves the same kind of valuable behind that the game's medium monsters drop when killed. Host only.</summary>
internal static class ValuableDrop
{
    // The game stops after a few drops per monster and level, so that one monster cannot be farmed.
    private const int MaximumPerLevel = 3;

    private static LevelGenerator? _level;
    private static readonly Dictionary<string, int> Dropped = new Dictionary<string, int>();

    public static void Spawn(MonsterContext monster, Vector3 position)
    {
        if (_level != LevelGenerator.Instance)
        {
            _level = LevelGenerator.Instance;
            Dropped.Clear();
        }

        GameObject? prefab = AssetManager.instance != null ? AssetManager.instance.enemyValuableMedium : null;
        Dropped.TryGetValue(monster.Definition.Name, out int before);
        if (prefab == null || before >= MaximumPerLevel)
        {
            return;
        }

        Dropped[monster.Definition.Name] = before + 1;
        if (SemiFunc.IsMultiplayer())
        {
            PhotonNetwork.InstantiateRoomObject("Valuables/" + prefab.name, position, Quaternion.identity, 0);
        }
        else
        {
            Object.Instantiate(prefab, position, Quaternion.identity);
        }

        monster.Log.LogInfo($"The monster dropped a valuable ({before + 1}/{MaximumPerLevel} in this level).");
    }
}
