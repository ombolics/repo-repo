using System;

namespace MonsterKit.Core;

/// <summary>Tunable numbers of <see cref="MonsterSoundDirector"/>.</summary>
public sealed class MonsterSoundSettings
{
    /// <summary>While idling or wandering, a growl comes after a random time between these (seconds).</summary>
    public float IdleSoundMin { get; set; } = 6f;

    public float IdleSoundMax { get; set; } = 14f;

    /// <summary>Distance covered per footstep sound, in metres.</summary>
    public float StepLength { get; set; } = 1.1f;

    /// <summary>The same while running (chasing, backing away). 0 = as <see cref="StepLength"/>.</summary>
    public float RunStepLength { get; set; }
}

/// <summary>
/// Turns what the brain did this frame into the noises the monster should make: transitions, punches, throws, a growl now and
/// then, and footsteps in proportion to the distance walked. No game types, so the timing is testable.
/// </summary>
public sealed class MonsterSoundDirector
{
    private readonly MonsterSoundSettings _settings;
    private readonly IRandomSource _random;
    private MonsterState _previous = MonsterState.Idle;
    private float _idleTimer;
    private float _stepDistance;

    public MonsterSoundDirector(MonsterSoundSettings settings, IRandomSource random)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _idleTimer = NextIdleDelay();
    }

    /// <summary>
    /// The cues for this frame. <paramref name="moving"/> says whether the body is really moving at the tick's speed (an
    /// arrived wanderer or a chaser standing in reach is not).
    /// </summary>
    public SoundCue Update(MonsterTick tick, float deltaTime, bool moving)
    {
        float dt = Math.Max(0f, deltaTime);
        SoundCue cues = SoundCue.None;
        MonsterState before = _previous;
        _previous = tick.State;

        if (tick.State == MonsterState.Dead)
        {
            return tick.StateChanged ? SoundCue.Death : SoundCue.None;
        }

        // The roar belongs to the moment it notices somebody: the threat pose, or a chase that starts without one. A chase after a
        // threat pose, punch or throw is just the fight going on.
        bool wasCalm = before == MonsterState.Idle || before == MonsterState.Wander
            || before == MonsterState.Search || before == MonsterState.Investigate;
        if (tick.StateChanged && (tick.State == MonsterState.Notice || (tick.State == MonsterState.Chase && wasCalm)))
        {
            cues |= SoundCue.Alert;
        }

        if (tick.StateChanged && tick.State == MonsterState.Stunned)
        {
            cues |= SoundCue.Hurt;
        }

        if (tick.AttackStarted)
        {
            cues |= SoundCue.AttackSwing;
        }

        if (tick.PunchLanded)
        {
            cues |= SoundCue.PunchHit;
        }

        if (tick.ThrowStarted)
        {
            cues |= SoundCue.ThrowStart;
        }

        if (tick.ThrowReleased)
        {
            cues |= SoundCue.ThrowRelease;
        }

        if (tick.State == MonsterState.Idle || tick.State == MonsterState.Wander)
        {
            _idleTimer -= dt;
            if (_idleTimer <= 0f)
            {
                cues |= SoundCue.Idle;
                _idleTimer = NextIdleDelay();
            }
        }

        bool runs = tick.State == MonsterState.Chase || tick.State == MonsterState.BackAway;
        float stepLength = runs && _settings.RunStepLength > 0f ? _settings.RunStepLength : _settings.StepLength;
        if (moving && tick.MoveSpeed > 0f && stepLength > 0.05f)
        {
            _stepDistance += tick.MoveSpeed * dt;
            if (_stepDistance >= stepLength)
            {
                cues |= SoundCue.Footstep;
                _stepDistance %= stepLength; // one step per frame at most, however long the frame
            }
        }
        else
        {
            _stepDistance = 0f;
        }

        return cues;
    }

    private float NextIdleDelay()
    {
        float low = Math.Max(0.1f, Math.Min(_settings.IdleSoundMin, _settings.IdleSoundMax));
        float high = Math.Max(low, Math.Max(_settings.IdleSoundMin, _settings.IdleSoundMax));
        return low + ((high - low) * _random.NextFloat());
    }
}
