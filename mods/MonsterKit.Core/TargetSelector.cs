using System.Collections.Generic;

namespace MonsterKit.Core;

/// <summary>One player the monster could go for.</summary>
public readonly struct TargetCandidate
{
    public TargetCandidate(int id, float distance, bool canSee)
    {
        Id = id;
        Distance = distance;
        CanSee = canSee;
    }

    public int Id { get; }

    public float Distance { get; }

    public bool CanSee { get; }
}

/// <summary>
/// Picks which player the monster goes for. It sticks to the one it has, so that it does not dither between two players at
/// similar distances, and only switches to one it can see: when it lost sight of the current one, or when the other is much closer.
/// </summary>
public static class TargetSelector
{
    // Another visible player has to be this much closer to steal the monster's attention.
    private const float SwitchRatio = 0.6f;

    /// <summary>Returns the id of the chosen candidate, or null if there is none.</summary>
    public static int? Select(int? currentId, IReadOnlyList<TargetCandidate> candidates)
    {
        TargetCandidate? current = null;
        TargetCandidate? nearestSeen = null;
        TargetCandidate? nearest = null;

        foreach (TargetCandidate candidate in candidates)
        {
            if (candidate.Id == currentId)
            {
                current = candidate;
            }

            if (candidate.CanSee && (nearestSeen == null || candidate.Distance < nearestSeen.Value.Distance))
            {
                nearestSeen = candidate;
            }

            if (nearest == null || candidate.Distance < nearest.Value.Distance)
            {
                nearest = candidate;
            }
        }

        if (current == null)
        {
            return (nearestSeen ?? nearest)?.Id;
        }

        bool switchTarget = nearestSeen != null
            && (!current.Value.CanSee || nearestSeen.Value.Distance < current.Value.Distance * SwitchRatio);
        return switchTarget ? nearestSeen!.Value.Id : current.Value.Id;
    }
}
