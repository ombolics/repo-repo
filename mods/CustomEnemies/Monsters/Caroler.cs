using MonsterKit;
using UnityEngine;

namespace CustomEnemies.Monsters;

/// <summary>Walks up to a player it sees and wants a song from them. A good singer is left alone, a bad one is beaten up.</summary>
internal static class Caroler
{
    public static readonly MonsterDefinition Definition = new MonsterDefinition("Caroler", "Caroler")
    {
        Defaults =
        {
            [nameof(MonsterConfig.SpawnKey)] = KeyCode.F1,
            [nameof(MonsterConfig.DemandEnabled)] = true,

            // All it has is its fists: a barrel in the middle of a choir would hit the wrong people.
            [nameof(MonsterConfig.ThrowEnabled)] = false,
            [nameof(MonsterConfig.BackAwayChance)] = 0f,
            [nameof(MonsterConfig.PunchDamage)] = 35,

            // Singing is noise too, and it should not come running to every song.
            [nameof(MonsterConfig.HearingFactor)] = 0.5f,
        },
    };
}
