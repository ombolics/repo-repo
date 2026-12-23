using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace BetterUtilities.Decoy;

/// <summary>
/// The few game fields we need that are not public in the real game assembly (the stripped GameLibs reference publicizes them).
/// Looked up once by name, so a game update that renames one is reported at startup.
/// </summary>
internal static class GameFields
{
    private static readonly FieldInfo? ParentEnemy = AccessTools.Field(typeof(EnemyParent), "Enemy");
    private static readonly FieldInfo? ParentSpawned = AccessTools.Field(typeof(EnemyParent), "Spawned");
    private static readonly FieldInfo? PlayerDisabled = AccessTools.Field(typeof(PlayerAvatar), "isDisabled");

    /// <summary>Names of required fields that this game version does not have (empty when all is well).</summary>
    public static string Missing()
    {
        var missing = new List<string>();
        if (ParentEnemy == null) { missing.Add("EnemyParent.Enemy"); }
        if (ParentSpawned == null) { missing.Add("EnemyParent.Spawned"); }
        if (PlayerDisabled == null) { missing.Add("PlayerAvatar.isDisabled"); }
        return string.Join(", ", missing);
    }

    /// <summary>The monster, or null while it is not in the level.</summary>
    public static Enemy? SpawnedEnemy(EnemyParent parent) =>
        ParentSpawned!.GetValue(parent) is true && ParentEnemy!.GetValue(parent) is Enemy enemy && enemy ? enemy : null;

    /// <summary>The player is dead or not in play yet.</summary>
    public static bool IsDisabled(PlayerAvatar player) => PlayerDisabled!.GetValue(player) is true;
}
