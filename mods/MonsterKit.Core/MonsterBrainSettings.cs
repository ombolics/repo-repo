namespace MonsterKit.Core;

/// <summary>Tunable numbers of <see cref="MonsterBrain"/>. Distances in metres, speeds in m/s, times in seconds.</summary>
public sealed class MonsterBrainSettings
{
    /// <summary>A target closer than this starts a chase.</summary>
    public float SightRange { get; set; } = 12f;

    /// <summary>A chased target is only lost beyond this (keep it larger than <see cref="SightRange"/>: that gap is the hysteresis).</summary>
    public float LoseSightRange { get; set; } = 18f;

    /// <summary>Distance at which the monster starts a punch and at which the punch can still hit.</summary>
    public float Reach { get; set; } = 2f;

    public float WanderSpeed { get; set; } = 1.5f;

    public float ChaseSpeed { get; set; } = 3.5f;

    public float IdlePauseMin { get; set; } = 2f;

    public float IdlePauseMax { get; set; } = 5f;

    /// <summary>How long one stroll lasts before the monster stops to idle again.</summary>
    public float WanderDurationMin { get; set; } = 8f;

    public float WanderDurationMax { get; set; } = 16f;

    /// <summary>While wandering, a new destination is picked this often.</summary>
    public float WanderRepathMin { get; set; } = 3f;

    public float WanderRepathMax { get; set; } = 6f;

    /// <summary>Pause between the end of one punch and the start of the next.</summary>
    public float AttackCooldown { get; set; } = 1.5f;

    /// <summary>Where in the attack clip (0 = start, 1 = end) the punch lands.</summary>
    public float PunchMoment { get; set; } = 0.5f;

    /// <summary>The monster may hurl something at a chased target. Off: it only ever runs up and punches.</summary>
    public bool ThrowEnabled { get; set; } = true;

    /// <summary>A throw needs the target at least this far away (closer, it punches instead).</summary>
    public float ThrowMinRange { get; set; } = 4f;

    /// <summary>A throw needs the target no further away than this.</summary>
    public float ThrowMaxRange { get; set; } = 10f;

    /// <summary>Pause between the end of one throw and the next.</summary>
    public float ThrowCooldown { get; set; } = 6f;

    /// <summary>Where in the throw clip (0 = start, 1 = end) the object leaves the hand.</summary>
    public float ThrowMoment { get; set; } = 0.5f;

    /// <summary>
    /// How long a chase goes on towards the last place the target was seen after it has been lost from sight (behind a wall,
    /// out of the view cone). Seeing it again resets the clock.
    /// </summary>
    public float ChaseMemory { get; set; } = 4f;

    /// <summary>Speed while searching the last known position after a lost chase.</summary>
    public float SearchSpeed { get; set; } = 2.5f;

    /// <summary>A search gives up after this long even if the last known position was not reached (e.g. it is unreachable).</summary>
    public float SearchDuration { get; set; } = 8f;

    /// <summary>How long it threatens a target it just spotted before it starts running. 0 = it runs at once.</summary>
    public float NoticeDuration { get; set; }

    /// <summary>Walking to a noise gives up after this long even if the place was not reached.</summary>
    public float InvestigateDuration { get; set; } = 15f;

    /// <summary>
    /// Chance (0 to 1) that after a punch it backs off to throw at a target closer than <see cref="ThrowMinRange"/>, once the
    /// throw is ready. 0 = it never backs off.
    /// </summary>
    public float BackAwayChance { get; set; }

    public float BackAwaySpeed { get; set; } = 3f;

    /// <summary>Backing off gives up after this long, even if there is still not enough room for a throw.</summary>
    public float BackAwayDuration { get; set; } = 2.5f;

    /// <summary>
    /// Instead of attacking a target it reached, it first demands something of it (see <see cref="MonsterState.Demand"/>), and
    /// only attacks when the demand is not met.
    /// </summary>
    public bool DemandEnabled { get; set; }

    /// <summary>How close it comes to its target to make the demand.</summary>
    public float DemandRange { get; set; } = 3f;

    /// <summary>A target that gets further away than this during the demand counts as refusing.</summary>
    public float DemandEscapeRange { get; set; } = 8f;

    /// <summary>After a demand was met it leaves everybody alone for this long.</summary>
    public float DemandContentTime { get; set; } = 45f;

    /// <summary>A leaving monster disappears after this long even if somebody is looking.</summary>
    public float LeaveDuration { get; set; } = 40f;

    /// <summary>
    /// Leaving ends with the monster disappearing. Off: it only goes somewhere else and carries on there, for monsters whose
    /// coming and going somebody else decides.
    /// </summary>
    public bool LeavesForGood { get; set; } = true;
}
