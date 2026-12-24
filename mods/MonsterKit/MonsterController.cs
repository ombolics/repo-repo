using System;
using System.Collections.Generic;
using System.Linq;
using MonsterKit.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterKit;

/// <summary>
/// Glue between the spawned model and <see cref="MonsterBrain"/>: finds out what the monster sees, hears and feels, asks the
/// brain what to do, then moves the model (NavMesh agent, or a straight line if there is no NavMesh) and carries out punches
/// and throws. Runs in singleplayer and on the host; other players get a <see cref="MonsterPuppet"/> that is told what happens.
/// For one of the game's own enemies it sits on the enemy object: the game's agent walks ahead, the game's physical body follows
/// it (<see cref="GameEnemyBody"/>), and the model follows the body.
/// </summary>
internal sealed class MonsterController : MonoBehaviour
{
    // A player on another floor is not a target: the planar distance would lie.
    private const float MaxHeightDifference = 3f;

    private const float EyeHeight = 1.5f;
    private const float RepathInterval = 0.25f;
    private const float ArriveDistance = 0.4f;
    private const float SnapshotInterval = 0.1f;

    // The game says every frame whether it is still stunned; this only has to outlast one frame.
    private const float StunRefresh = 0.15f;

    // Its own footfall and the things it knocks over are not worth investigating.
    private const float OwnNoiseRadius = 2.5f;

    // Beyond this nobody is considered to be watching it.
    private const float WatchDistance = 30f;

    private static readonly float[] RetreatAngles = { 0f, 35f, -35f, 70f, -70f };

    private static int _nextId = 1;

    private readonly List<PlayerAvatar> _players = new List<PlayerAvatar>();
    private readonly List<TargetCandidate> _candidates = new List<TargetCandidate>();
    private readonly StuckDetector _stuck = new StuckDetector();

    private MonsterContext _monster = null!;
    private MonsterConfig _config = null!;
    private MonsterBrain _brain = null!;
    private MonsterView _view = null!;
    private Transform _model = null!;
    private GameEnemyBody? _body;
    private MonsterHealth _health = null!;
    private MonsterHurtbox? _hurtbox;
    private ObstaclePusher? _pusher;
    private NavMeshAgent? _agent;

    private int _id;
    private MonsterState _state = MonsterState.Idle;
    private bool _killed;
    private bool _killedByDamage;
    private float _corpseTimer;
    private bool _failed;
    private bool _leaveRequested;

    private int? _targetId;
    private Vector3? _lastSeen;
    private Vector3? _noise;
    private bool _heardNoise;

    private bool _hasDestination;
    private Vector3 _destination;
    private MonsterState _destinationState;
    private float _repathTimer;
    private float _offMeshTimer;
    private Vector3 _previousPosition;

    private int _visionMask;
    private float _yawOffset;
    private float _snapshotTimer;

    /// <summary>The monster is dead (its body may still be lying there).</summary>
    public bool IsDead => _killed;

    // Where it stands, for its senses and fists. A game enemy's own transform is only where it wants to be.
    private Vector3 Here => _body != null ? _body.Feet : transform.position;

    public void Initialize(GameObject model, IEnumerable<AnimationClip> clips, MonsterContext monster, SoundLibrary sounds, GameEnemyBody? body)
    {
        _body = body;
        _model = model.transform;
        MonsterConfig config = monster.Config;
        _monster = monster;
        _config = config;
        _id = body != null ? body.Id : (UnityEngine.Random.Range(1, 1 << 16) << 12) | (_nextId++ & 0xFFF);
        _yawOffset = body != null ? 0f : config.YawOffset.Value; // the body applies it to the model
        _previousPosition = Here;
        _view = new MonsterView(model, clips, monster, sounds);
        _health = new MonsterHealth(config.MaxHealth.Value);

        var settings = new MonsterBrainSettings
        {
            SightRange = config.SightRange.Value,
            LoseSightRange = config.LoseSightRange.Value,
            Reach = config.Reach.Value,
            WanderSpeed = config.WanderSpeed.Value,
            ChaseSpeed = config.ChaseSpeed.Value,
            AttackCooldown = config.AttackCooldown.Value,
            PunchMoment = config.PunchMoment.Value,
            ThrowEnabled = config.ThrowEnabled.Value,
            ThrowMinRange = config.ThrowMinRange.Value,
            ThrowMaxRange = config.ThrowMaxRange.Value,
            ThrowCooldown = config.ThrowCooldown.Value,
            ThrowMoment = config.ThrowMoment.Value,
            ChaseMemory = config.ChaseMemory.Value,
            SearchSpeed = config.SearchSpeed.Value,
            SearchDuration = config.SearchDuration.Value,
            NoticeDuration = config.NoticeDuration.Value,
            BackAwayChance = config.BackAwayChance.Value,
            BackAwaySpeed = config.BackAwaySpeed.Value,
            DemandEnabled = config.DemandEnabled.Value && monster.Definition.Demand != null,
            DemandRange = config.DemandRange.Value,
            DemandEscapeRange = config.DemandEscapeRange.Value,
            DemandContentTime = config.DemandContentTime.Value,
            LeavesForGood = body == null,
        };
        _brain = new MonsterBrain(settings, new SystemRandomSource());

        _visionMask = (int)SemiFunc.LayerMaskGetVisionObstruct() | LayerMask.GetMask("HideTriggers");
        if (body == null)
        {
            _hurtbox = MonsterHurtbox.Attach(transform, config.BodyRadius.Value, config.BodyHeight.Value,
                config.HurtByObjects.Value, config.ObjectStunMass.Value, config.ObjectStunTime.Value, OnHit);
        }

        _pusher = config.PushObstacles.Value ? new ObstaclePusher() : null;
        MonsterNoise.Heard += OnNoise;

        if (!GameFields.AllFound())
        {
            _monster.Log.LogWarning("A game field the monster reads was not found (game update?): it may misjudge which players are dead, sneaking or done with the level.");
        }

        SetUpNavigation();

        _monster.Log.LogInfo($"Monster AI on: sight {settings.SightRange} m, lose {settings.LoseSightRange} m, reach {settings.Reach} m, " +
                           $"punch {config.PunchDamage.Value} damage (damage {(config.DamageEnabled.Value ? "on" : "off")}), " +
                           $"health {(config.MaxHealth.Value > 0 ? config.MaxHealth.Value.ToString() : "endless")}, " +
                           $"{(_agent != null ? "NavMesh movement" : "straight-line movement (no NavMesh)")}, " +
                           $"vision {(config.VisionEnabled.Value ? "on (line of sight, view cone)" : "off (sees through walls)")}. " +
                           $"{config.KillKey.Value} kills it.");
    }

    /// <summary>Its time is over: it walks away once it is calm and disappears when nobody is looking.</summary>
    public void RequestLeave()
    {
        if (!_leaveRequested)
        {
            _leaveRequested = true;
            _monster.Log.LogInfo("Monster: time to leave.");
        }
    }

    private void Update()
    {
        if (_failed || _brain == null)
        {
            return;
        }

        try
        {
            Step(Time.deltaTime);
        }
        catch (Exception e)
        {
            // Stop for good instead of repeating the same exception every frame.
            _failed = true;
            _monster.Log.LogError($"Monster AI stopped after an error: {e}");
        }
    }

    private void Step(float deltaTime)
    {
        if (Hotkey.WasPressedThisFrame(_config.KillKey.Value) && !_killed)
        {
            _monster.Log.LogInfo("Monster killed by hotkey.");
            if (_body != null)
            {
                _body.Kill(); // comes back as OnGameDeath
            }
            else
            {
                _killed = true;
            }
        }

        if (_body != null && !TickBody(deltaTime))
        {
            return;
        }

        PlayerSight.Living(_players);
        _health.Tick(deltaTime);
        if (!_killed)
        {
            _hurtbox?.Check();
        }

        PlayerAvatar? target = ChooseTarget(out float? distance, out bool canSee);
        if (canSee)
        {
            _lastSeen = target!.transform.position;
        }

        // The quiet minutes at the start of a level, in which the game's own monsters do not move either.
        bool waits = _body != null && _state == MonsterState.Idle && !canSee && SemiFunc.EnemySpawnIdlePause();
        MonsterTick tick = _brain.Tick(waits ? 0f : deltaTime, new MonsterSenses
        {
            IsAlive = !_killed,
            TargetDistance = distance,
            CanSee = canSee,
            AtDestination = AtDestination(),
            DetectionTime = target != null ? DetectionTimeFor(target, distance!.Value) : 0f,
            HeardNoise = _heardNoise,
            ShouldLeave = _leaveRequested,
            Unobserved = _state == MonsterState.Leave && IsUnobserved(),
            DemandVerdict = _state == MonsterState.Demand ? _monster.Definition.Demand!.Verdict : DemandVerdict.Pending,
        });
        _heardNoise = false;

        if (tick.StateChanged)
        {
            _monster.Log.LogInfo($"Monster: {_state} -> {tick.State}{(target != null ? $" (target {distance:F1} m away, {(canSee ? "in view" : "not in view")})" : string.Empty)}");
        }

        MonsterState before = _state;
        _state = tick.State;
        if (_state == MonsterState.Leave && _body != null)
        {
            _leaveRequested = false;
        }

        if (_state == MonsterState.Demand && before != MonsterState.Demand)
        {
            _monster.Definition.Demand!.Begin(target!);
        }
        else if (_state != MonsterState.Demand && before == MonsterState.Demand)
        {
            _monster.Definition.Demand!.End(_brain.IsAngry && !_killed);
        }

        if (tick.Despawn)
        {
            _monster.Log.LogInfo("Monster left the level.");
            Destroy(gameObject);
            return;
        }

        if (tick.PunchLanded)
        {
            Punch();
        }

        if (tick.ThrowReleased && target != null)
        {
            ThrowBarrel(target.transform.position);
        }

        SetGoal(tick, target, deltaTime);
        bool moving = Move(tick, deltaTime);
        RecoverIfStuck(moving, deltaTime);
        if (moving)
        {
            _pusher?.Tick(deltaTime, Here, TravelDirection(), tick.MoveSpeed);
        }

        Rotate(tick, target, canSee, moving, deltaTime);
        _view.Update(tick, moving, deltaTime);

        // The brain needs the real length of the animation that has just been chosen, to time the hit.
        if (tick.AttackStarted)
        {
            _brain.AttackDuration = _view.AttackDuration;
        }

        if (tick.ThrowStarted)
        {
            _brain.ThrowDuration = _view.ThrowDuration;
        }

        SendSnapshot(tick, moving, deltaTime);
        UpdateCorpse(deltaTime);
    }

    /// <summary>The game took health from it. Every machine flashes by itself.</summary>
    public void OnGameHurt()
    {
        _view.Flash();
        SuspectNearest();
    }

    /// <summary>The game says it is dead. It is handed back once its death has been played.</summary>
    public void OnGameDeath()
    {
        _monster.Log.LogInfo("Monster killed.");
        _view.Flash();
        _killed = true;
        _killedByDamage = true;
    }

    // What the game does with its enemy. False = it has just been put away.
    private bool TickBody(float deltaTime)
    {
        GameEnemyBody body = _body!;
        if (body.MustGo)
        {
            _monster.Log.LogInfo("The game takes the monster out of the level for a while.");
            body.Despawn();
            return false;
        }

        body.Pose(_model, deltaTime);
        if (_killed)
        {
            body.HoldStill();
        }
        else if (body.IsStunned)
        {
            if (_state != MonsterState.Stunned)
            {
                SuspectNearest();
            }

            _brain.Stun(StunRefresh);
        }

        _leaveRequested |= !IsEngaged() && body.ShouldMoveOn();
        return true;
    }

    // ---- senses -------------------------------------------------------------------------------------------------------

    private PlayerAvatar? ChooseTarget(out float? distance, out bool canSee)
    {
        _candidates.Clear();
        foreach (PlayerAvatar player in _players)
        {
            Vector3 toPlayer = player.transform.position - Here;
            if (Mathf.Abs(toPlayer.y) <= MaxHeightDifference)
            {
                toPlayer.y = 0f;
                _candidates.Add(new TargetCandidate(player.GetInstanceID(), toPlayer.magnitude, CanSee(player, toPlayer.magnitude)));
            }
        }

        if (_targetId != null && _brain.IsLockedOn)
        {
            // Nobody can draw it away from the one it is dealing with. If that one is gone, it has to calm down first.
            _targetId = _candidates.Any(c => c.Id == _targetId) ? _targetId : null;
        }
        else
        {
            _targetId = TargetSelector.Select(_targetId, _candidates);
        }

        distance = null;
        canSee = false;
        if (_targetId == null)
        {
            return null;
        }

        TargetCandidate chosen = _candidates.First(c => c.Id == _targetId);
        distance = chosen.Distance;
        canSee = chosen.CanSee;
        return _players.First(p => p.GetInstanceID() == _targetId);
    }

    // A calm monster has to spot somebody: view cone, shorter sight for sneaking players. Once it is after somebody it keeps its
    // eyes on them, and only walls or the distance shake it off.
    private bool IsEngaged()
    {
        switch (_state)
        {
            case MonsterState.Notice:
            case MonsterState.Chase:
            case MonsterState.Attack:
            case MonsterState.Throw:
            case MonsterState.BackAway:
            case MonsterState.Demand:
                return true;
            default:
                return false;
        }
    }

    private bool CanSee(PlayerAvatar player, float planarDistance)
    {
        bool engaged = IsEngaged();
        float range = engaged ? _config.LoseSightRange.Value : _config.SightRange.Value;
        if (planarDistance > range)
        {
            return false;
        }

        if (!_config.VisionEnabled.Value)
        {
            return true;
        }

        Vector3 eye = Here + (Vector3.up * EyeHeight);
        Vector3 toPlayer = PlayerSight.EyesOf(player) - eye;
        float angle = Vector3.Angle(Facing(), Vector3.ProjectOnPlane(toPlayer, Vector3.up));
        float factor = engaged
            ? 1f
            : MonsterVision.StanceFactor(
                GameFields.IsPlayerCrouching(player), GameFields.IsPlayerCrawling(player),
                _config.CrouchSightFactor.Value, _config.CrawlSightFactor.Value);

        // The ray is the expensive part, so it comes last.
        return MonsterVision.CanSee(planarDistance, angle, true, range, _config.CloseSightRange.Value, engaged ? 360f : _config.ViewCone.Value, factor)
            && PlayerSight.IsClear(eye, eye + toPlayer, _visionMask);
    }

    private float DetectionTimeFor(PlayerAvatar player, float distance)
    {
        return MonsterVision.DetectionTime(
            distance, _config.CloseSightRange.Value, GameFields.IsPlayerCrouching(player), GameFields.IsPlayerCrawling(player),
            _config.DetectionTime.Value, _config.CrouchDetectionTime.Value, _config.CrawlDetectionTime.Value);
    }

    private void OnNoise(Vector3 position, float radius)
    {
        if (_killed || !_config.HearingEnabled.Value)
        {
            return;
        }

        float distance = Vector3.Distance(position, Here);
        if (distance > OwnNoiseRadius && distance <= radius * _config.HearingFactor.Value)
        {
            _noise = position;
            _heardNoise = true;
        }
    }

    private bool IsUnobserved()
    {
        Vector3 body = Here + (Vector3.up * EyeHeight);
        return !_players.Any(p => Vector3.Distance(p.transform.position, body) <= WatchDistance
                                  && PlayerSight.IsClear(PlayerSight.EyesOf(p), body, _visionMask));
    }

    // Whether the body has got to where the current state is heading, or has nowhere to go.
    private bool AtDestination()
    {
        bool followsTarget = _state == MonsterState.Search || (IsEngaged() && _state != MonsterState.BackAway) || _state == MonsterState.Stunned;
        Vector3? goal = followsTarget ? _lastSeen : (_hasDestination ? _destination : (Vector3?)null);
        if (goal == null)
        {
            return true;
        }

        Vector3 delta = goal.Value - Here;
        delta.y = 0f;
        if (delta.magnitude <= ArriveDistance + 0.4f)
        {
            return true;
        }

        // The end of the path counts too: the goal itself may be somewhere the monster cannot walk to.
        return _hasDestination && _destinationState == _state && PathFinished();
    }

    // ---- being hurt ---------------------------------------------------------------------------------------------------

    private void OnHit(MonsterHit hit)
    {
        if (_killed || !_health.TryHit(hit.SourceId, hit.Damage, hit.Immunity))
        {
            return;
        }

        _monster.Log.LogInfo($"Monster hit by {hit.Source}: {(hit.Damage == int.MaxValue ? "lethal" : hit.Damage.ToString())} damage, " +
                           $"{_health.Current} health left{(hit.StunTime > 0f ? $", stunned for {hit.StunTime:F1} s" : string.Empty)}.");
        _view.Flash();
        Send(new MonsterMessage { Kind = MessageKind.Hurt }, reliable: true);

        if (_health.IsDead)
        {
            _killed = true;
            _killedByDamage = true;
            return;
        }

        SuspectNearest();
        _brain.Stun(hit.StunTime);
    }

    // Being hit or grabbed gives the attacker away: most likely the nearest player.
    private void SuspectNearest()
    {
        PlayerAvatar? attacker = _players.OrderBy(p => (p.transform.position - Here).sqrMagnitude).FirstOrDefault();
        if (attacker != null)
        {
            _lastSeen = attacker.transform.position;
            _noise = _lastSeen;
            _heardNoise = true;
        }
    }

    private void UpdateCorpse(float deltaTime)
    {
        // Killed by the test key: the body stays, so that its last pose can be looked at.
        if (!_killedByDamage)
        {
            return;
        }

        _corpseTimer += deltaTime;
        if (_corpseTimer < _config.CorpseTime.Value)
        {
            return;
        }

        if (_body != null)
        {
            _body.Despawn(); // drops the valuable too
            return;
        }

        if (_config.DropValuable.Value)
        {
            ValuableDrop.Spawn(_monster, transform.position + Vector3.up);
        }

        Destroy(gameObject);
    }

    // ---- movement -----------------------------------------------------------------------------------------------------

    private void SetUpNavigation()
    {
        if (_body != null)
        {
            _agent = _body.Agent;
            _agent.stoppingDistance = 0.1f;
            _agent.acceleration = 12f;
            return;
        }

        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            _monster.Log.LogWarning("No NavMesh within 5 m of the spawn point: the monster moves in straight lines and stops at walls.");
            return;
        }

        transform.position = hit.position;
        NavMeshAgent agent = gameObject.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 1.8f;
        agent.acceleration = 12f;
        agent.angularSpeed = 0f;
        agent.stoppingDistance = 0.1f;
        agent.updateRotation = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        agent.speed = _config.WanderSpeed.Value;
        agent.Warp(hit.position);

        if (!agent.isOnNavMesh)
        {
            _monster.Log.LogWarning("The NavMesh agent could not be placed on the NavMesh (agent type mismatch?): using straight-line movement.");
            Destroy(agent);
            return;
        }

        _agent = agent;
    }

    // Where the current state wants to go. The brain only knows "at destination"; the places are chosen here.
    private void SetGoal(MonsterTick tick, PlayerAvatar? target, float deltaTime)
    {
        _repathTimer -= deltaTime;
        switch (tick.State)
        {
            case MonsterState.Chase:
            case MonsterState.Search:
                // Heads for where the player was last SEEN, not for where they are: that is what makes breaking contact work.
                if (_lastSeen.HasValue && (tick.StateChanged || _repathTimer <= 0f))
                {
                    _repathTimer = RepathInterval;
                    GoTo(_lastSeen.Value);
                }

                break;
            case MonsterState.Investigate:
                if (_noise.HasValue && (tick.StateChanged || _noise.Value != _destination))
                {
                    GoTo(NavMesh.SamplePosition(_noise.Value, out NavMeshHit near, 4f, NavMesh.AllAreas) ? near.position : _noise.Value);
                    _noise = _destination;
                }

                break;
            case MonsterState.Wander:
                // A new idea only when the last one is finished: level points are often further than one interval away.
                if (tick.StateChanged || (tick.NewWanderDestination && AtDestination()))
                {
                    PickWanderDestination();
                }

                break;
            case MonsterState.BackAway:
                if (tick.StateChanged)
                {
                    PickRetreat(target);
                }

                break;
            case MonsterState.Leave:
                if (tick.StateChanged)
                {
                    LevelPoint far = SemiFunc.LevelPointGetFurthestFromPlayer(transform.position, 5f);
                    _hasDestination = false;
                    if (far != null)
                    {
                        GoTo(far.transform.position);
                    }
                }

                break;
        }
    }

    private void GoTo(Vector3 place)
    {
        _destination = place;
        _destinationState = _state;
        _hasDestination = _agent == null || (_agent.isOnNavMesh && _agent.SetDestination(place));
    }

    private void PickWanderDestination()
    {
        _hasDestination = false;
        if (_config.RoamLevelPoints.Value && _agent != null && LevelGenerator.Instance != null)
        {
            // The points the game's own monsters patrol; the truck and the start room are left alone.
            List<LevelPoint> startRoom = SemiFunc.LevelPointsGetInStartRoom();
            LevelPoint[] points = SemiFunc.LevelPointGetWithinDistance(transform.position, 4f, _config.RoamDistance.Value)
                .Where(p => p != null && !p.Truck && !startRoom.Contains(p))
                .ToArray();
            if (points.Length > 0)
            {
                GoTo(points[UnityEngine.Random.Range(0, points.Length)].transform.position);
                return;
            }
        }

        float angle = UnityEngine.Random.value * Mathf.PI * 2f;
        float radius = _config.WanderRadius.Value * Mathf.Lerp(0.4f, 1f, UnityEngine.Random.value);
        Vector3 candidate = transform.position + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        if (_agent == null)
        {
            GoTo(candidate);
        }
        else if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            GoTo(hit.position); // otherwise nothing is walkable that way: stay put until the next interval
        }
    }

    // A free spot on the far side from the target; none means it is cornered and the brain goes back to fighting.
    private void PickRetreat(PlayerAvatar? target)
    {
        _hasDestination = false;
        if (target == null || _agent == null)
        {
            return;
        }

        Vector3 away = Vector3.ProjectOnPlane(transform.position - target.transform.position, Vector3.up);
        away = away.sqrMagnitude < 0.01f ? -Facing() : away.normalized;
        foreach (float angle in RetreatAngles)
        {
            Vector3 candidate = transform.position + (Quaternion.Euler(0f, angle, 0f) * away * (_config.ThrowMinRange.Value + 1f));
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
            {
                GoTo(hit.position);
                return;
            }
        }
    }

    /// <summary>Applies the brain's speed. Returns whether the model is actually walking or running.</summary>
    private bool Move(MonsterTick tick, float deltaTime)
    {
        bool wantsToMove = tick.MoveSpeed > 0.01f && _hasDestination;
        if (_agent == null)
        {
            return wantsToMove && MoveStraight(tick, deltaTime);
        }

        if (!_agent.isOnNavMesh)
        {
            ReturnToNavMesh(deltaTime);
            return false;
        }

        _offMeshTimer = 0f;
        _agent.speed = tick.MoveSpeed;
        if (_body != null)
        {
            _body.Walk(wantsToMove);
            return wantsToMove && !PathFinished();
        }

        if (!wantsToMove && !_agent.isStopped)
        {
            _agent.velocity = Vector3.zero;
        }

        _agent.isStopped = !wantsToMove;
        return wantsToMove && !PathFinished();
    }

    private bool PathFinished()
    {
        return _agent != null && _agent.isOnNavMesh && !_agent.pathPending
            && _agent.remainingDistance <= _agent.stoppingDistance + ArriveDistance;
    }

    private void ReturnToNavMesh(float deltaTime)
    {
        _offMeshTimer += deltaTime;
        if (_offMeshTimer < 1f)
        {
            return;
        }

        _offMeshTimer = 0f;
        Vector3? place = null;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            place = hit.position;
        }
        else if (LevelGenerator.Instance != null)
        {
            LevelPoint? nearest = SemiFunc.LevelPointsGetAll()
                .Where(p => p != null)
                .OrderBy(p => (p.transform.position - transform.position).sqrMagnitude)
                .FirstOrDefault();
            place = nearest != null ? nearest.transform.position : (Vector3?)null;
        }

        if (place.HasValue && _agent!.Warp(place.Value))
        {
            _hasDestination = false;
            _monster.Log.LogInfo("Monster was off the NavMesh and has been put back.");
        }
    }

    private void RecoverIfStuck(bool moving, float deltaTime)
    {
        Vector3 here = Here;
        float moved = Vector3.Distance(here, _previousPosition);
        _previousPosition = here;
        if (_stuck.Tick(deltaTime, moving, moved))
        {
            // Forget the goal: the brain sees "at destination" and does something else.
            _hasDestination = false;
            _lastSeen = null;
            _monster.Log.LogInfo($"Monster is stuck ({_state}): giving up on this destination.");
        }
    }

    // Fallback without a NavMesh: walk straight towards the destination, stop at obstacles, follow the ground.
    private bool MoveStraight(MonsterTick tick, float deltaTime)
    {
        Vector3 delta = _destination - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= ArriveDistance)
        {
            return false;
        }

        Vector3 direction = delta.normalized;
        float step = tick.MoveSpeed * deltaTime;
        Vector3 chest = transform.position + (Vector3.up * 0.6f);
        if (Physics.Raycast(chest, direction, out RaycastHit wall, step + 0.4f, ~0, QueryTriggerInteraction.Ignore)
            && !wall.transform.IsChildOf(transform))
        {
            // Blocked: give up on this destination, a new one comes with the next interval.
            _hasDestination = false;
            return false;
        }

        Vector3 next = transform.position + (direction * step);
        if (Physics.Raycast(next + (Vector3.up * 1.5f), Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore)
            && !ground.transform.IsChildOf(transform))
        {
            next.y = ground.point.y;
        }

        transform.position = next;
        return true;
    }

    // The rotation is the facing direction turned by the model's yaw offset.
    private Vector3 Facing()
    {
        return Vector3.ProjectOnPlane(transform.rotation * Quaternion.Euler(0f, -_yawOffset, 0f) * Vector3.forward, Vector3.up).normalized;
    }

    private Vector3 TravelDirection()
    {
        Vector3 ahead = (_agent != null ? _agent.steeringTarget : _destination) - transform.position;
        return Vector3.ProjectOnPlane(ahead, Vector3.up).normalized;
    }

    private void Rotate(MonsterTick tick, PlayerAvatar? target, bool canSee, bool moving, float deltaTime)
    {
        Vector3 look = Vector3.zero;
        if (moving)
        {
            look = TravelDirection();
        }
        else if (IsEngaged() && _state != MonsterState.BackAway)
        {
            Vector3? focus = target != null && canSee ? target.transform.position : _lastSeen;
            look = focus.HasValue ? Vector3.ProjectOnPlane(focus.Value - transform.position, Vector3.up) : look;
        }

        if (look.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion wanted = Quaternion.LookRotation(look.normalized) * Quaternion.Euler(0f, _yawOffset, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, _config.TurnSpeed.Value * deltaTime);
    }

    // ---- attacks ------------------------------------------------------------------------------------------------------

    private void Punch()
    {
        if (!_config.DamageEnabled.Value)
        {
            _monster.Log.LogInfo("Punch landed (damage is switched off).");
            return;
        }

        Vector3 forward = Facing();
        int damage = _config.PunchDamage.Value;
        MonsterFist.Strike(Here, forward, _config.Reach.Value, damage, _config.PunchForce.Value, _config.PunchTumbleTime.Value,
            _body != null ? _body.Enemy : null);
        Send(
            new MonsterMessage
            {
                Kind = MessageKind.Punch,
                Position = Here.ToPoint(),
                Yaw = Quaternion.LookRotation(forward).eulerAngles.y,
                Amount = _config.Reach.Value,
                Damage = damage,
                Force = _config.PunchForce.Value,
            },
            reliable: true);
        _monster.Log.LogInfo($"Punch landed: {damage} damage.");
    }

    private void ThrowBarrel(Vector3 target)
    {
        Vector3 forward = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
        forward = forward.sqrMagnitude < 0.0001f ? Facing() : forward.normalized;

        // From the monster's hand height, a little in front of it; at the player's chest (their position is around the feet/waist).
        Vector3 from = Here + (Vector3.up * _config.ThrowHeight.Value) + (forward * 0.6f);
        Vector3 to = target + (Vector3.up * 0.5f);
        float size = _config.ExplosionSize.Value;
        int damage = _config.DamageEnabled.Value ? _config.ExplosionDamage.Value : 0;
        float force = _config.ExplosionForce.Value;
        int id = _id;
        MonsterContext monster = _monster;

        // The barrel outlives a monster that is removed in the meantime, so the callback must not touch the monster itself.
        ThrownBarrel.Launch(from, to, _config.ThrowFlightTime.Value, position =>
        {
            GameExplosion.TrySpawn(position, size, damage, force);
            MonsterNetwork.Send(
                monster,
                new MonsterMessage { Kind = MessageKind.Explosion, MonsterId = id, Position = position.ToPoint(), Amount = size, Damage = damage, Force = force },
                reliable: true);
        });
        Send(
            new MonsterMessage { Kind = MessageKind.Barrel, Position = from.ToPoint(), Target = to.ToPoint(), Amount = _config.ThrowFlightTime.Value },
            reliable: true);
        _monster.Log.LogInfo("Barrel thrown.");
    }

    // ---- network ------------------------------------------------------------------------------------------------------

    private void SendSnapshot(MonsterTick tick, bool moving, float deltaTime)
    {
        _snapshotTimer -= deltaTime;
        if (_snapshotTimer > 0f && !tick.StateChanged)
        {
            return;
        }

        _snapshotTimer = SnapshotInterval;
        Send(
            new MonsterMessage
            {
                Kind = MessageKind.Snapshot,
                Position = Here.ToPoint(),
                Yaw = transform.eulerAngles.y,
                State = tick.State,
                Moving = moving,
                Amount = tick.MoveSpeed,
            },
            reliable: tick.StateChanged);
    }

    private void Send(MonsterMessage message, bool reliable)
    {
        message.MonsterId = _id;
        MonsterNetwork.Send(_monster, message, reliable);
    }

    private void OnDestroy()
    {
        MonsterNoise.Heard -= OnNoise;
        _view?.Stop();
        if (_state == MonsterState.Demand)
        {
            _monster.Definition.Demand?.End(attacks: false);
        }

        if (_id != 0 && _body == null)
        {
            Send(new MonsterMessage { Kind = MessageKind.Despawn }, reliable: true);
        }
    }
}
