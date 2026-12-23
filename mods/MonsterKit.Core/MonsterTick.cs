namespace MonsterKit.Core;

/// <summary>What <see cref="MonsterBrain.Tick"/> decided for one frame.</summary>
public readonly struct MonsterTick
{
    public MonsterTick(MonsterState state, bool stateChanged, float moveSpeed, bool attackStarted, bool punchLanded, bool newWanderDestination, bool throwStarted = false, bool throwReleased = false, bool despawn = false)
    {
        State = state;
        StateChanged = stateChanged;
        MoveSpeed = moveSpeed;
        AttackStarted = attackStarted;
        PunchLanded = punchLanded;
        NewWanderDestination = newWanderDestination;
        ThrowStarted = throwStarted;
        ThrowReleased = throwReleased;
        Despawn = despawn;
    }

    public MonsterState State { get; }

    /// <summary>The state differs from the one before this tick.</summary>
    public bool StateChanged { get; }

    /// <summary>Speed the body should move at; 0 when it should stand still.</summary>
    public float MoveSpeed { get; }

    /// <summary>A punch begins this tick: start the attack animation.</summary>
    public bool AttackStarted { get; }

    /// <summary>The punch connects this tick (once per attack, only if the target was still in reach).</summary>
    public bool PunchLanded { get; }

    /// <summary>While wandering: pick a fresh destination now.</summary>
    public bool NewWanderDestination { get; }

    /// <summary>A throw begins this tick: start the throw animation.</summary>
    public bool ThrowStarted { get; }

    /// <summary>The thrown object leaves the hand this tick (once per throw, only if there is still a target to throw at).</summary>
    public bool ThrowReleased { get; }

    /// <summary>A leaving monster is out of sight (or out of time): remove it from the level now.</summary>
    public bool Despawn { get; }
}
