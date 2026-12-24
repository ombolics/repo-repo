using MonsterKit;
using UnityEngine;

namespace CustomEnemies.Monsters;

/// <summary>Walks up to a player it sees and wants a song from them. A good singer is left alone, a bad one is beaten up.</summary>
internal static class Caroler
{
    public static readonly MonsterDefinition Definition = new MonsterDefinition("Caroler", "Caroler")
    {
        // As big as the model is; the clip is made for a body that hangs in somebody's beam or lies on the floor.
        GameEnemy = new GameEnemySettings { Radius = 0.35f, Height = 2.05f, StunClip = "Dangle" },

        Defaults =
        {
            [nameof(MonsterConfig.SpawnKey)] = KeyCode.F1,
            [nameof(MonsterConfig.DemandEnabled)] = true,

            // All it has is its fists: a barrel in the middle of a choir would hit the wrong people.
            [nameof(MonsterConfig.ThrowEnabled)] = false,
            [nameof(MonsterConfig.BackAwayChance)] = 0f,
            [nameof(MonsterConfig.PunchDamage)] = 35,

            // Its steps are made for these speeds (.claude/skills/new-monster/models/Caroler.cs).
            [nameof(MonsterConfig.WalkClipSpeed)] = 1.5f,
            [nameof(MonsterConfig.RunClipSpeed)] = 3.5f,
            [nameof(MonsterConfig.StepLength)] = 0.68f,
            [nameof(MonsterConfig.RunStepLength)] = 1.09f,

            // Singing is noise too, and it should not come running to every song.
            [nameof(MonsterConfig.HearingFactor)] = 0.5f,
        },
    };
}
