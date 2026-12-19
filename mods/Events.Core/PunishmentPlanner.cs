using System;
using System.Collections.Generic;

namespace Events.Core;

/// <summary>One monster to spawn: which danger-level pool (1-3) it comes from and how long after the failure it appears.</summary>
public readonly struct MonsterSpawn
{
    public MonsterSpawn(int difficulty, float delaySeconds)
    {
        Difficulty = difficulty;
        DelaySeconds = delaySeconds;
    }

    public int Difficulty { get; }

    public float DelaySeconds { get; }
}

/// <summary>The price of failing: monsters from the game's own danger-level pools, staggered so they do not pop in on one frame.</summary>
public static class PunishmentPlanner
{
    public const int MaxMonsters = 12;

    public static IReadOnlyList<MonsterSpawn> Plan(int baseCount, float extraPerLevel, int levelsCompleted, float staggerSeconds, int seed)
    {
        int count = Math.Min(MaxMonsters, Math.Max(0, baseCount + (int)Math.Floor(extraPerLevel * Math.Max(0, levelsCompleted))));
        if (count == 0)
        {
            return Array.Empty<MonsterSpawn>();
        }

        var rng = new Random(seed);
        float stagger = Math.Max(0f, staggerSeconds);
        var spawns = new MonsterSpawn[count];

        for (int i = 0; i < count; i++)
        {
            spawns[i] = new MonsterSpawn(PickDifficulty(levelsCompleted, rng), i * stagger);
        }

        return spawns;
    }

    // Early levels draw danger level 1 only; the pool widens as the run goes on, mirroring the game's own scaling.
    private static int PickDifficulty(int levelsCompleted, Random rng)
    {
        double roll = rng.NextDouble();
        if (levelsCompleted < 3)
        {
            return 1;
        }

        if (levelsCompleted < 6)
        {
            return roll < 0.6 ? 1 : 2;
        }

        return roll < 0.2 ? 1 : roll < 0.75 ? 2 : 3;
    }
}
