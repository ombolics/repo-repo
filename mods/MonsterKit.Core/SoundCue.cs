using System;

namespace MonsterKit.Core;

/// <summary>Moments of the monster's life that may make a noise. Several can happen in the same frame, hence flags.</summary>
[Flags]
public enum SoundCue
{
    None = 0,

    /// <summary>An occasional growl while idling or wandering.</summary>
    Idle = 1,

    /// <summary>It just noticed a target and starts the chase.</summary>
    Alert = 2,

    /// <summary>One footstep.</summary>
    Footstep = 4,

    /// <summary>A punch begins (the swing through the air).</summary>
    AttackSwing = 8,

    /// <summary>A punch connects.</summary>
    PunchHit = 16,

    /// <summary>The wind-up of a throw begins.</summary>
    ThrowStart = 32,

    /// <summary>The thrown object leaves the hand.</summary>
    ThrowRelease = 64,

    Death = 128,

    /// <summary>It was knocked out.</summary>
    Hurt = 256,
}
