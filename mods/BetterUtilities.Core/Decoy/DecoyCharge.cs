using System;

namespace BetterUtilities.Core.Decoy;

/// <summary>One player's ability: a single charge that comes back after a cooldown.</summary>
public sealed class DecoyCharge
{
    private float _remaining;
    private float _cooldown = 1f;

    public bool Ready => _remaining <= 0f;

    /// <summary>Seconds until the next decoy, 0 when ready.</summary>
    public float Remaining => _remaining;

    /// <summary>0 right after a throw, 1 when ready.</summary>
    public float Progress => Ready ? 1f : 1f - Math.Min(1f, _remaining / _cooldown);

    /// <summary>Uses the charge. False (and nothing happens) while it is still recharging.</summary>
    public bool TryUse(float cooldownSeconds)
    {
        if (!Ready)
        {
            return false;
        }

        _cooldown = Math.Max(0.01f, cooldownSeconds);
        _remaining = Math.Max(0f, cooldownSeconds);
        return true;
    }

    /// <summary>Returns true in the one tick in which the charge becomes ready again.</summary>
    public bool Tick(float deltaTime)
    {
        if (Ready)
        {
            return false;
        }

        _remaining = Math.Max(0f, _remaining - deltaTime);
        return Ready;
    }

    /// <summary>Makes the ability ready at once (a new level).</summary>
    public void Reset() => _remaining = 0f;
}
