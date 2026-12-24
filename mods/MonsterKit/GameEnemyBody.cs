using System;
using System.Collections.Generic;
using System.Linq;
using MonsterKit.Core;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterKit;

/// <summary>
/// Sits on the game's enemy object of one of our monsters, on every machine. Whenever the game lets the enemy into the level it
/// gives it a model and, on the host, a brain (<see cref="MonsterController"/>); the other players get a
/// <see cref="MonsterPuppet"/>. Both go again when the game puts the enemy away.
/// </summary>
internal sealed class GameEnemyBody : MonoBehaviour
{
    private const float TurnRate = 18f;
    private const float FallSpeed = 6f;
    private const float FreezeTime = 0.2f;

    private readonly List<Collider> _switchedOff = new List<Collider>();

    private GameEnemyKind? _kind;
    private Enemy _enemy = null!;
    private EnemyParent _parent = null!;
    private EnemyHealth _health = null!;
    private EnemyRigidbody _body = null!;
    private EnemyNavMeshAgent _navigation = null!;
    private PhotonView _view = null!;
    private float _feet;

    private GameObject? _model;
    private MonsterController? _controller;
    private MonsterPuppet? _puppet;
    private bool _dead;

    private (Vector3 Position, Quaternion Rotation)? _summon;

    public int Id => _view.ViewID;

    public Enemy Enemy => _enemy;

    public NavMeshAgent Agent { get; private set; } = null!;

    /// <summary>Where the physical body stands. The enemy object itself runs ahead of it.</summary>
    public Vector3 Feet => _body.transform.position + (Vector3.down * _feet);

    public bool IsStunned => _enemy.IsStunned();

    /// <summary>The game wants it to go: its time is up, or it is stuck.</summary>
    public bool MustGo => _enemy.CurrentState == EnemyState.Despawn && !IsStunned && !_dead;

    /// <summary>How far the feet are below the body's origin.</summary>
    public static float FeetBelow(EnemyRigidbody body, Enemy enemy) => body.transform.position.y - enemy.transform.position.y;

    public void Summon(Vector3 position, Quaternion rotation) => _summon = (position, rotation);

    /// <summary>Host: carries out a <see cref="Summon"/> as soon as the game's timers allow. Runs while this object is switched off too.</summary>
    public void TickSummon()
    {
        if (_summon == null || _parent == null)
        {
            return;
        }

        if (!_parent.EnableObject.activeSelf)
        {
            _parent.DespawnedTimerSet(0f);
        }
        else if (_controller != null && !_dead)
        {
            Arrive();
        }
    }

    public void Apply(MonsterMessage message)
    {
        if (_puppet != null)
        {
            _puppet.Apply(message);
        }
    }

    /// <summary>Moves the model to the body: stiffly while it lives, so that it dangles when lifted, upright on the ground when dead.</summary>
    public void Pose(Transform model, float deltaTime)
    {
        Transform body = _body.transform;
        float blend = 1f - Mathf.Exp(-TurnRate * deltaTime);
        Quaternion turn = Quaternion.Euler(0f, _kind!.Monster.Config.YawOffset.Value, 0f);
        if (!_dead)
        {
            model.rotation = Quaternion.Slerp(model.rotation, body.rotation * turn, blend);
            model.position = body.position - (model.up * _feet);
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(model.forward, Vector3.up);
        if (forward.sqrMagnitude > 0.001f)
        {
            model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(forward), blend);
        }

        Vector3 ground = Physics.Raycast(body.position + (Vector3.up * 0.3f), Vector3.down, out RaycastHit hit, 15f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore)
            ? hit.point
            : Feet;
        model.position = Vector3.MoveTowards(model.position, ground, FallSpeed * deltaTime);
    }

    public void Kill() => _health.Hurt(int.MaxValue / 2, transform.forward);

    /// <summary>Keeps the body where it died until the model has played its death.</summary>
    public void HoldStill() => _enemy.FreezeTimer = FreezeTime;

    /// <summary>Lets the agent walk, or keeps it standing. The game's own component would undo a change made on the agent itself.</summary>
    public void Walk(bool walk) => _navigation.Stop(walk ? 0f : 0.1f);

    /// <summary>Hands it back to the game, which drops the valuable of a killed one and lets it return after a while.</summary>
    public void Despawn() => _parent.Despawn();

    /// <summary>The game's director wants everybody near the players to move on. Asking clears the request.</summary>
    public bool ShouldMoveOn() => SemiFunc.EnemyForceLeave(_enemy);

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();
        _parent = GetComponentInParent<EnemyParent>();
        _health = GetComponent<EnemyHealth>();
        _navigation = GetComponent<EnemyNavMeshAgent>();
        _view = GetComponent<PhotonView>();
        Agent = GetComponent<NavMeshAgent>();
        _body = _parent.GetComponentInChildren<EnemyRigidbody>(true);
        _feet = FeetBelow(_body, _enemy);
        _kind = GameEnemyKind.Find(_parent.enemyName);
        if (_kind == null)
        {
            MonsterHost.Log.LogError($"'{_parent.enemyName}' was created, but no monster has that name.");
            return;
        }

        _kind.Bodies.Add(this);
        GetComponent<EnemyStateSpawn>().OnSpawn.AddListener(() => Guard(Enter));
        _health.onHurt.AddListener(() => Guard(Hurt));
        _health.onDeath.AddListener(() => Guard(Die));
    }

    private void OnDisable() => Leave();

    private void OnDestroy() => _kind?.Bodies.Remove(this);

    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            _kind!.Monster.Log.LogError($"An event of the game's enemy failed: {e}");
        }
    }

    // The game has just switched the enemy on.
    private void Enter()
    {
        Leave();
        bool host = SemiFunc.IsMasterClientOrSingleplayer();
        if (host)
        {
            if (_summon != null)
            {
                Arrive();
            }
            else if (!SemiFunc.EnemySpawn(_enemy))
            {
                return; // no free place now; the game tries again in a few seconds
            }

            // The game does this only for the monsters a level starts with.
            foreach (PlayerAvatar player in SemiFunc.PlayerGetList())
            {
                _enemy.PlayerAdded(player.photonView.ViewID);
            }
        }

        MonsterRunner runner = _kind!.Runner;
        _model = runner.CreateModel(Feet, transform.rotation, _parent.EnableObject.transform);
        if (host)
        {
            _controller = gameObject.AddComponent<MonsterController>();
            _controller.Initialize(_model, runner.Clips, _kind.Monster, runner.Sounds, this);
        }
        else
        {
            _puppet = _model.AddComponent<MonsterPuppet>();
            _puppet.Initialize(runner.Clips, _kind.Monster, runner.Sounds, this);
        }
    }

    private void Arrive()
    {
        transform.rotation = _summon!.Value.Rotation;
        _enemy.EnemyTeleported(_summon.Value.Position);
        _summon = null;
    }

    private void Leave()
    {
        if (_controller != null)
        {
            Destroy(_controller);
        }

        if (_model != null)
        {
            Destroy(_model);
        }

        _controller = null;
        _puppet = null;
        _model = null;
        _dead = false;
        foreach (Collider part in _switchedOff.Where(c => c != null))
        {
            part.enabled = true;
        }

        _switchedOff.Clear();
    }

    private void Hurt()
    {
        if (_controller != null)
        {
            _controller.OnGameHurt();
        }

        if (_puppet != null)
        {
            _puppet.Flash();
        }
    }

    private void Die()
    {
        _dead = true;

        // Nobody should bump into, or carry around, a standing body while the model lies on the ground.
        foreach (Collider part in _body.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger))
        {
            part.enabled = false;
            _switchedOff.Add(part);
        }

        if (_controller != null)
        {
            _controller.OnGameDeath();
        }
    }
}
