using System.Collections.Generic;

namespace BetterUtilities.Core.Decoy;

/// <summary>The host's check on what other players claim to throw: one per cooldown, from where they stand, at a sane speed.</summary>
public sealed class ThrowGate
{
    /// <summary>Highest launch speed that is accepted; also the upper limit of the setting.</summary>
    public const float MaxSpeed = 20f;

    /// <summary>How far from the player's position (as the host sees it) a throw may start; the network lags behind.</summary>
    public const float MaxReach = 6f;

    // Two machines do not measure two minutes alike, and messages take a varying time to arrive.
    private const float Tolerance = 2f;

    private readonly Dictionary<int, float> _lastThrow = new();

    public bool Accept(int actor, float now, float cooldown, float distanceFromPlayer, float speed)
    {
        if (speed > MaxSpeed + 0.5f || distanceFromPlayer > MaxReach)
        {
            return false;
        }

        if (_lastThrow.TryGetValue(actor, out float last) && now - last < cooldown - Tolerance)
        {
            return false;
        }

        _lastThrow[actor] = now;
        return true;
    }

    /// <summary>A new level: everybody starts with a charge.</summary>
    public void Reset() => _lastThrow.Clear();
}
