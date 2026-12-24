namespace MonsterKit.Core;

/// <summary>What the prototype monster is doing right now.</summary>
public enum MonsterState
{
    /// <summary>Standing still, waiting for a random pause to pass.</summary>
    Idle,

    /// <summary>Strolling between random destinations.</summary>
    Wander,

    /// <summary>Running after the target.</summary>
    Chase,

    /// <summary>Playing one punch; the hit lands partway through.</summary>
    Attack,

    /// <summary>Lost sight of the target for good: walks (slower than a chase) to where it was last seen, then gives up.</summary>
    Search,

    /// <summary>Winding up and hurling something at the target from a distance; the throw leaves the hand partway through.</summary>
    Throw,

    /// <summary>Terminal: the monster stays dead.</summary>
    Dead,

    /// <summary>Just spotted a target: stands and threatens it for a moment before running, so the player can react.</summary>
    Notice,

    /// <summary>Heard something: walks to where the noise came from and looks around.</summary>
    Investigate,

    /// <summary>Retreats from a target that is too close to throw at, to get room for a throw.</summary>
    BackAway,

    /// <summary>Knocked out by a hit: does nothing until it recovers.</summary>
    Stunned,

    /// <summary>Its time in the level is over: walks away and disappears once nobody is looking.</summary>
    Leave,

    /// <summary>Stands in front of its target and wants something from it; the mod says whether it got it.</summary>
    Demand,
}
