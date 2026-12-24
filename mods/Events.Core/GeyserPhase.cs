namespace Events.Core;

public enum GeyserPhase
{
    /// <summary>Nothing started yet.</summary>
    Idle,

    /// <summary>The countdown runs.</summary>
    Running,

    /// <summary>Time is up, but the carts' counter may still be catching up (it only refreshes every 0.5 s).</summary>
    Grace,

    /// <summary>Enough value reached the carts. Terminal.</summary>
    Succeeded,

    /// <summary>The time (and the grace) ran out first: the punishment is due. Terminal.</summary>
    Failed,

    /// <summary>Stopped from outside (level ended, everyone died, host left). No reward, no punishment. Terminal.</summary>
    Aborted,
}
