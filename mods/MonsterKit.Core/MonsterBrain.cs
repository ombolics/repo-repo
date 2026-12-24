using System;

namespace MonsterKit.Core;

/// <summary>
/// The monster's decisions, without any game types: feed it time and the distance to the target every frame, it says what
/// state to be in, how fast to move and when a punch starts and lands. Randomness comes from an injected source.
/// </summary>
public sealed class MonsterBrain
{
    // Stepping out of range for a moment is not running away yet.
    private const float EscapeGrace = 2f;

    private readonly MonsterBrainSettings _settings;
    private readonly IRandomSource _random;

    private readonly float _sightRange;
    private readonly float _loseSightRange;
    private readonly float _reach;

    private float _stateTimer;
    private float _repathTimer;
    private float _cooldown;
    private float _attackElapsed;
    private bool _punched;
    private float _attackDuration = 1f;

    private float _unseenTimer;

    // Seconds the target has been in view while the monster was calm; drains again when it is out of view.
    private float _awareness;
    private bool _wantsBackAway;
    private MonsterState _reported;

    // Demand: how long the target has been out of range, and how long the monster stays content after it got what it wanted.
    private float _escapeTimer;
    private float _contentTimer;

    private float _throwCooldown;
    private float _throwElapsed;
    private bool _thrown;
    private float _throwDuration = 1f;

    public MonsterBrain(MonsterBrainSettings settings, IRandomSource random)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _random = random ?? throw new ArgumentNullException(nameof(random));

        // A lose range below the sight range would make the chase flicker; clamp rather than trust the config.
        _sightRange = Math.Max(0f, settings.SightRange);
        _loseSightRange = Math.Max(_sightRange, settings.LoseSightRange);
        _reach = Math.Max(0f, settings.Reach);

        State = MonsterState.Idle;
        _stateTimer = RandomBetween(settings.IdlePauseMin, settings.IdlePauseMax);
    }

    public MonsterState State { get; private set; }

    /// <summary>Its demand was refused: it attacks until it calms down.</summary>
    public bool IsAngry { get; private set; }

    /// <summary>It is after one particular target, and nobody else may take that target's place.</summary>
    public bool IsLockedOn => State == MonsterState.Demand || IsAngry;

    /// <summary>
    /// Length of the attack animation in seconds. Set it when <see cref="MonsterTick.AttackStarted"/> is reported (once the
    /// clip is chosen); the punch moment is a fraction of it. Values below a millisecond are ignored.
    /// </summary>
    public float AttackDuration
    {
        get => _attackDuration;
        set
        {
            if (value > 0.001f)
            {
                _attackDuration = value;
            }
        }
    }

    /// <summary>Length of the throw animation in seconds; set it when <see cref="MonsterTick.ThrowStarted"/> is reported.</summary>
    public float ThrowDuration
    {
        get => _throwDuration;
        set
        {
            if (value > 0.001f)
            {
                _throwDuration = value;
            }
        }
    }

    /// <summary>
    /// Knocks the monster out for <paramref name="seconds"/>, whatever it was doing (a punch or throw in progress is cancelled).
    /// A longer stun already running is kept. The change is reported by the next tick.
    /// </summary>
    public void Stun(float seconds)
    {
        if (State == MonsterState.Dead || seconds <= 0f)
        {
            return;
        }

        _stateTimer = State == MonsterState.Stunned ? Math.Max(_stateTimer, seconds) : seconds;
        State = MonsterState.Stunned;
    }

    /// <summary>Shorthand for a tick without noises, detection delay or leaving; see <see cref="MonsterSenses"/>.</summary>
    public MonsterTick Tick(float deltaTime, float? targetDistance, bool isAlive, bool canSee = true, bool atDestination = false)
    {
        return Tick(deltaTime, new MonsterSenses
        {
            TargetDistance = targetDistance,
            IsAlive = isAlive,
            CanSee = canSee,
            AtDestination = atDestination,
        });
    }

    /// <summary>Advances the brain by <paramref name="deltaTime"/> seconds. A monster that is not alive dies and stays dead.</summary>
    public MonsterTick Tick(float deltaTime, MonsterSenses senses)
    {
        float dt = Math.Max(0f, deltaTime);
        float? targetDistance = senses.TargetDistance;
        var events = default(TickEvents);

        if (!senses.IsAlive)
        {
            State = MonsterState.Dead;
        }

        if (State == MonsterState.Dead)
        {
            return Build(0f, events);
        }

        _cooldown = Math.Max(0f, _cooldown - dt);
        _throwCooldown = Math.Max(0f, _throwCooldown - dt);
        _contentTimer = Math.Max(0f, _contentTimer - dt);

        // Everything that needs the monster to notice or aim at the target uses this, not the bare distance.
        float? seenDistance = senses.CanSee ? targetDistance : null;

        switch (State)
        {
            case MonsterState.Idle:
            case MonsterState.Wander:
            case MonsterState.Investigate:
            case MonsterState.Search:
                TickCalm(dt, senses, seenDistance, ref events);
                break;
            case MonsterState.Notice:
                TickNotice(dt, targetDistance);
                break;
            case MonsterState.BackAway:
                TickBackAway(dt, senses);
                break;
            case MonsterState.Stunned:
                TickStunned(dt, seenDistance);
                break;
            case MonsterState.Demand:
                TickDemand(dt, senses, ref events);
                break;
            case MonsterState.Leave:
                _stateTimer -= dt;
                if (_settings.LeavesForGood)
                {
                    events.Despawn = senses.Unobserved || _stateTimer <= 0f;
                }
                else if (senses.AtDestination || _stateTimer <= 0f)
                {
                    EnterIdle();
                }

                break;
            case MonsterState.Attack:
                TickAttack(dt, targetDistance, ref events);
                return Build(SpeedFor(targetDistance, senses.AtDestination), events);
            case MonsterState.Throw:
                TickThrow(dt, targetDistance, ref events);
                return Build(SpeedFor(targetDistance, senses.AtDestination), events);
        }

        // A chase entered above is evaluated in the same tick, so a target in reach is punched at once.
        if (State == MonsterState.Chase)
        {
            TickChase(dt, senses, seenDistance, ref events);
        }

        return Build(SpeedFor(targetDistance, senses.AtDestination), events);
    }

    // Idle, wandering, checking a noise or searching: may notice a target, hear something, or be told to leave.
    private void TickCalm(float dt, MonsterSenses senses, float? seenDistance, ref TickEvents events)
    {
        _stateTimer -= dt;

        bool inView = _contentTimer <= 0f && InRange(seenDistance, _sightRange);
        _awareness = inView ? _awareness + dt : Math.Max(0f, _awareness - dt);

        // Searching means it already knows somebody is around: no second detection delay and no second threat pose.
        if (inView && (State == MonsterState.Search || _awareness >= senses.DetectionTime))
        {
            NoticeTarget(alreadyAlert: State == MonsterState.Search);
            return;
        }

        if (senses.ShouldLeave)
        {
            State = MonsterState.Leave;
            _stateTimer = Math.Max(0.1f, _settings.LeaveDuration);
            return;
        }

        if (senses.HeardNoise)
        {
            State = MonsterState.Investigate;
            _stateTimer = Math.Max(0.1f, _settings.InvestigateDuration);
            return; // "at destination" still refers to the previous goal in this tick
        }

        switch (State)
        {
            case MonsterState.Idle:
                if (_stateTimer <= 0f)
                {
                    EnterWander();
                    events.NewWanderDestination = true;
                }

                break;
            case MonsterState.Wander:
                _repathTimer -= dt;
                if (_stateTimer <= 0f)
                {
                    EnterIdle();
                }
                else if (_repathTimer <= 0f)
                {
                    _repathTimer = RandomBetween(_settings.WanderRepathMin, _settings.WanderRepathMax);
                    events.NewWanderDestination = true;
                }

                break;
            default: // Investigate, Search
                if (senses.AtDestination || _stateTimer <= 0f)
                {
                    EnterIdle(); // the look-around pause
                }

                break;
        }
    }

    private void TickNotice(float dt, float? targetDistance)
    {
        _stateTimer -= dt;
        if (!targetDistance.HasValue)
        {
            EnterIdle();
        }
        else if (_stateTimer <= 0f)
        {
            EnterChase();
        }
    }

    private void TickBackAway(float dt, MonsterSenses senses)
    {
        _stateTimer -= dt;
        if (!senses.TargetDistance.HasValue)
        {
            EnterIdle();
        }
        else if (senses.AtDestination || _stateTimer <= 0f || senses.TargetDistance.Value >= _settings.ThrowMinRange)
        {
            EnterChase(); // enough room (the throw follows in this very tick), cornered, or took too long
        }
    }

    private void TickStunned(float dt, float? seenDistance)
    {
        _stateTimer -= dt;
        if (_stateTimer > 0f)
        {
            return;
        }

        if (InRange(seenDistance, _loseSightRange))
        {
            EnterChase();
        }
        else
        {
            EnterSearch(); // somebody hit it: it goes looking
        }
    }

    private void TickChase(float dt, MonsterSenses senses, float? seenDistance, ref TickEvents events)
    {
        _unseenTimer = InRange(seenDistance, _loseSightRange) ? 0f : _unseenTimer + dt;

        if (!senses.TargetDistance.HasValue)
        {
            EnterIdle(); // nobody left to chase (target gone, or dead)
        }
        else if (!InRange(senses.TargetDistance, _loseSightRange) || _unseenTimer > Math.Max(0f, _settings.ChaseMemory))
        {
            EnterSearch();
        }
        else if (!senses.CanSee && senses.AtDestination)
        {
            EnterIdle(); // reached the last known position and nothing is there
        }
        else if (_settings.DemandEnabled && !IsAngry)
        {
            if (InRange(seenDistance, Math.Max(_reach, _settings.DemandRange)))
            {
                State = MonsterState.Demand;
                _escapeTimer = 0f;
            }
        }
        else if (_wantsBackAway && _settings.ThrowEnabled && _throwCooldown <= 0f && seenDistance < _settings.ThrowMinRange)
        {
            _wantsBackAway = false;
            State = MonsterState.BackAway;
            _stateTimer = Math.Max(0.1f, _settings.BackAwayDuration);
        }
        else if (InRange(seenDistance, _reach) && _cooldown <= 0f)
        {
            State = MonsterState.Attack;
            _attackElapsed = 0f;
            _punched = false;
            events.AttackStarted = true;
        }
        else if (CanThrow(seenDistance))
        {
            State = MonsterState.Throw;
            _throwElapsed = 0f;
            _thrown = false;
            events.ThrowStarted = true;
        }
    }

    private void TickDemand(float dt, MonsterSenses senses, ref TickEvents events)
    {
        _escapeTimer = InRange(senses.TargetDistance, _settings.DemandEscapeRange) ? 0f : _escapeTimer + dt;
        if (!senses.TargetDistance.HasValue)
        {
            EnterIdle();
        }
        else if (senses.DemandVerdict == DemandVerdict.Met)
        {
            _contentTimer = Math.Max(0f, _settings.DemandContentTime);
            _awareness = 0f;
            EnterWander();
            events.NewWanderDestination = true;
        }
        else if (senses.DemandVerdict == DemandVerdict.Refused || _escapeTimer > EscapeGrace)
        {
            IsAngry = true;
            EnterChase();
        }
    }

    private void TickAttack(float dt, float? targetDistance, ref TickEvents events)
    {
        _attackElapsed += dt;

        if (!_punched && _attackElapsed >= _settings.PunchMoment.Clamp01() * _attackDuration)
        {
            _punched = true;
            events.PunchLanded = InRange(targetDistance, _reach);
        }

        if (_attackElapsed >= _attackDuration)
        {
            _cooldown = Math.Max(0f, _settings.AttackCooldown);
            _wantsBackAway = _settings.BackAwayChance > 0f && _random.NextFloat() < _settings.BackAwayChance;
            ContinueOrGiveUp(targetDistance);
        }
    }

    private void TickThrow(float dt, float? targetDistance, ref TickEvents events)
    {
        _throwElapsed += dt;

        if (!_thrown && _throwElapsed >= _settings.ThrowMoment.Clamp01() * _throwDuration)
        {
            _thrown = true;
            events.ThrowReleased = targetDistance.HasValue;
        }

        if (_throwElapsed >= _throwDuration)
        {
            _throwCooldown = Math.Max(0f, _settings.ThrowCooldown);
            ContinueOrGiveUp(targetDistance);
        }
    }

    private void ContinueOrGiveUp(float? targetDistance)
    {
        if (InRange(targetDistance, _loseSightRange))
        {
            EnterChase();
        }
        else
        {
            EnterIdle();
        }
    }

    private void NoticeTarget(bool alreadyAlert)
    {
        if (alreadyAlert || _settings.NoticeDuration <= 0f)
        {
            EnterChase();
            return;
        }

        State = MonsterState.Notice;
        _stateTimer = _settings.NoticeDuration;
        _awareness = 0f;
    }

    private float SpeedFor(float? targetDistance, bool atDestination)
    {
        switch (State)
        {
            case MonsterState.Wander:
                return Math.Max(0f, _settings.WanderSpeed);
            case MonsterState.Search:
            case MonsterState.Investigate:
            case MonsterState.Leave:
                return atDestination ? 0f : Math.Max(0f, _settings.SearchSpeed);
            case MonsterState.BackAway:
                return Math.Max(0f, _settings.BackAwaySpeed);
            case MonsterState.Chase:
                // Standing in reach while the cooldown runs: face the target, do not push into it.
                return InRange(targetDistance, _reach) ? 0f : Math.Max(0f, _settings.ChaseSpeed);
            default:
                return 0f;
        }
    }

    private MonsterTick Build(float speed, TickEvents events)
    {
        // Compared with the last reported state, not the one at the start of the tick: a stun changes the state in between.
        bool changed = State != _reported;
        _reported = State;
        return new MonsterTick(State, changed, speed, events.AttackStarted, events.PunchLanded, events.NewWanderDestination,
            events.ThrowStarted, events.ThrowReleased, events.Despawn);
    }

    private bool CanThrow(float? targetDistance)
    {
        return _settings.ThrowEnabled
            && _throwCooldown <= 0f
            && targetDistance.HasValue
            && targetDistance.Value >= Math.Max(_reach, _settings.ThrowMinRange)
            && targetDistance.Value <= Math.Min(_loseSightRange, _settings.ThrowMaxRange);
    }

    private void EnterChase()
    {
        State = MonsterState.Chase;
        _unseenTimer = 0f;
        _awareness = 0f;
    }

    private void EnterIdle()
    {
        State = MonsterState.Idle;
        IsAngry = false;
        _stateTimer = RandomBetween(_settings.IdlePauseMin, _settings.IdlePauseMax);
    }

    private void EnterSearch()
    {
        State = MonsterState.Search;
        _stateTimer = Math.Max(0.1f, _settings.SearchDuration);
    }

    private void EnterWander()
    {
        State = MonsterState.Wander;
        _stateTimer = RandomBetween(_settings.WanderDurationMin, _settings.WanderDurationMax);
        _repathTimer = RandomBetween(_settings.WanderRepathMin, _settings.WanderRepathMax);
    }

    private static bool InRange(float? distance, float range) => distance.HasValue && distance.Value <= range;

    private float RandomBetween(float min, float max)
    {
        float low = Math.Max(0f, Math.Min(min, max));
        float high = Math.Max(low, Math.Max(min, max));
        return low + ((high - low) * _random.NextFloat());
    }

    private struct TickEvents
    {
        public bool AttackStarted;
        public bool PunchLanded;
        public bool NewWanderDestination;
        public bool ThrowStarted;
        public bool ThrowReleased;
        public bool Despawn;
    }
}

internal static class FloatExtensions
{
    public static float Clamp01(this float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
}
