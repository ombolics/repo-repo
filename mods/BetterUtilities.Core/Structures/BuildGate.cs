using System.Collections.Generic;

namespace BetterUtilities.Core.Structures;

/// <summary>
/// The host's check on who may build: once per cooldown, near where they stand, one structure each and not more than
/// <see cref="MaxStanding"/> in the level, so that a full squad cannot chain them into a permanent refuge.
/// </summary>
public sealed class BuildGate
{
    public const int MaxStanding = 2;

    /// <summary>How far from the player (as the host sees them) a structure may start; the network lags behind.</summary>
    public const float MaxReach = 5f;

    // Two machines do not measure three minutes alike, and messages take a varying time to arrive.
    private const float Tolerance = 2f;

    private readonly Dictionary<int, float> _lastBuild = new();

    /// <param name="actor">Who asks.</param>
    /// <param name="now">The host's clock.</param>
    /// <param name="cooldown">Seconds between two builds.</param>
    /// <param name="distanceFromPlayer">From the player to the structure.</param>
    /// <param name="builders">Who built what stands right now, one entry per structure.</param>
    /// <param name="pose">What they ask for.</param>
    public bool Accept(
        int actor, float now, float cooldown, float distanceFromPlayer, IReadOnlyCollection<int> builders, StructurePose pose)
    {
        if (!pose.IsSane || !(distanceFromPlayer <= MaxReach) || builders.Count >= MaxStanding)
        {
            return false;
        }

        foreach (int builder in builders)
        {
            if (builder == actor)
            {
                return false;
            }
        }

        if (_lastBuild.TryGetValue(actor, out float last) && now - last < cooldown - Tolerance)
        {
            return false;
        }

        _lastBuild[actor] = now;
        return true;
    }

    /// <summary>A new level: everybody starts with a charge.</summary>
    public void Reset() => _lastBuild.Clear();
}
