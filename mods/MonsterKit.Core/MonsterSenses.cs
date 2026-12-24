namespace MonsterKit.Core;

/// <summary>Everything the monster perceives in one frame, as plain values. Input of <see cref="MonsterBrain.Tick(float, MonsterSenses)"/>.</summary>
public struct MonsterSenses
{
    public bool IsAlive { get; set; }

    /// <summary>Distance to the target in metres, or null when there is no target at all.</summary>
    public float? TargetDistance { get; set; }

    /// <summary>
    /// The target is in line of sight and view cone. Without it a target is not noticed, not attacked and not thrown at, and a
    /// chase is only kept up for <see cref="MonsterBrainSettings.ChaseMemory"/> seconds.
    /// </summary>
    public bool CanSee { get; set; }

    /// <summary>The body has reached the place the current state was heading for (or has nowhere to go).</summary>
    public bool AtDestination { get; set; }

    /// <summary>How long the target has to stay in view before a calm monster notices it. 0 = at once.</summary>
    public float DetectionTime { get; set; }

    /// <summary>A noise worth checking was heard since the last tick.</summary>
    public bool HeardNoise { get; set; }

    /// <summary>The monster's time in the level is over; it leaves as soon as it is not busy with a target.</summary>
    public bool ShouldLeave { get; set; }

    /// <summary>Whether the target did what the monster demands. Only read in <see cref="MonsterState.Demand"/>.</summary>
    public DemandVerdict DemandVerdict { get; set; }

    /// <summary>No player can see the monster right now.</summary>
    public bool Unobserved { get; set; }
}
