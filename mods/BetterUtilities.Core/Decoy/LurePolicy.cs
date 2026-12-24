using System;
using System.Collections.Generic;

namespace BetterUtilities.Core.Decoy;

/// <summary>Which kind of state machine a state name comes from; the same word can mean different things.</summary>
public enum BrainKind
{
    /// <summary>The state machine most monsters have of their own.</summary>
    Own,

    /// <summary>The leader of a pack (gnomes, bangers), which decides for all of them.</summary>
    Pack,

    /// <summary>The states shared by all monsters; only the Headman lives by them alone.</summary>
    Shared,
}

public enum LureAction
{
    /// <summary>Leave it to what it is doing.</summary>
    None,

    /// <summary>Report the decoy's noise to it.</summary>
    Call,

    /// <summary>It is after a player and would not listen: make it forget them, then report the noise.</summary>
    BreakOffAndCall,
}

/// <summary>
/// Decides what the decoy does to a monster. The game's monsters only follow a noise while they idle or roam; one that already
/// hunts a player ignores it, which is exactly when a decoy is thrown. So a hunt is broken off first, but only while the
/// monster is still running after its prey. Attacks, stuns, spawning, leaving and anything unknown are never cut short, because
/// a monster torn out of those can hang.
/// </summary>
public static class LurePolicy
{
    /// <summary>Within this distance a monster has arrived and is not called again.</summary>
    public const float Arrived = 2.5f;

    /// <summary>Seconds between two calls to a monster that is free to go.</summary>
    public const float RepeatCall = 1.5f;

    /// <summary>Seconds after which a monster that is already on its way is called again.</summary>
    public const float RepeatOnTheWay = 4f;

    private static readonly HashSet<string> _hunting = new(StringComparer.Ordinal)
    {
        "Notice", "PlayerNotice", "GoToPlayer", "GotoPlayer", "PlayerGoTo", "MoveToPlayer", "GoToPlayerAngry",
        "SeekPlayer", "Seek", "TargetPlayer", "Sneak", "BackAwayPlayer",
    };

    private static readonly HashSet<string> _packHunting = new(StringComparer.Ordinal) { "AttackSet", "AttackPlayer" };

    private static readonly HashSet<string> _sharedHunting = new(StringComparer.Ordinal)
    {
        "ChaseBegin", "Chase", "ChaseSlow", "Sneak",
    };

    private static readonly HashSet<string> _free = new(StringComparer.Ordinal)
    {
        "Idle", "IdleBreak", "IdleBreaker", "IdleSmall", "Roam", "RoamFast", "RoamAggro", "RoamSmall", "CeilingRoam",
        "ChangeDestination", "Roaming", "ChaseEnd",
    };

    /// <summary>The state a hunting monster is put in so that it listens again.</summary>
    /// <param name="monster">The game's class name of the monster.</param>
    public static string CalmState(string monster) =>
        monster == "EnemyBirthdayBoy" ? "SeekPlayer" : "Idle"; // while idle he only cares about noises from far away

    /// <param name="kind">Where <paramref name="state"/> comes from.</param>
    /// <param name="state">Name of the monster's current state.</param>
    /// <param name="distance">Metres between the monster and the decoy.</param>
    /// <param name="sinceCall">Seconds since this monster was last called by this decoy.</param>
    public static LureAction Decide(BrainKind kind, string state, float distance, float sinceCall)
    {
        HashSet<string> hunting = kind switch
        {
            BrainKind.Pack => _packHunting,
            BrainKind.Shared => _sharedHunting,
            _ => _hunting,
        };

        if (hunting.Contains(state))
        {
            return LureAction.BreakOffAndCall;
        }

        if (distance <= Arrived)
        {
            return LureAction.None;
        }

        if (_free.Contains(state))
        {
            return sinceCall >= RepeatCall ? LureAction.Call : LureAction.None;
        }

        bool onTheWay = state.StartsWith("Investigate", StringComparison.Ordinal);
        return onTheWay && sinceCall >= RepeatOnTheWay ? LureAction.Call : LureAction.None;
    }
}
