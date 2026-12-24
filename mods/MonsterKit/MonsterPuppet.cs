using System;
using System.Collections.Generic;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// The monster as the other players see it. It decides nothing: it follows what the host reports, plays the matching animation
/// and sounds, and disappears when the reports stop.
/// </summary>
internal sealed class MonsterPuppet : MonoBehaviour
{
    private const float Timeout = 5f;
    private const float TeleportDistance = 5f;
    private const float FollowRate = 12f;

    private MonsterContext _monster = null!;
    private MonsterView _view = null!;
    private GameEnemyBody? _body;
    private Vector3 _position;
    private Quaternion _rotation;
    private MonsterState _state = MonsterState.Idle;
    private MonsterState _shown = MonsterState.Idle;
    private bool _moving;
    private float _speed;
    private float _silence;
    private bool _punched;
    private bool _released;
    private bool _failed;

    public void Initialize(IEnumerable<AnimationClip> clips, MonsterContext monster, SoundLibrary sounds, GameEnemyBody? body)
    {
        _body = body;
        _monster = monster;
        _view = new MonsterView(gameObject, clips, monster, sounds);
        _position = transform.position;
        _rotation = transform.rotation;
    }

    public void Flash() => _view.Flash();

    public void Apply(MonsterMessage message)
    {
        _silence = 0f;
        switch (message.Kind)
        {
            case MessageKind.Snapshot:
                _position = message.Position.ToVector();
                _rotation = Quaternion.Euler(0f, message.Yaw, 0f);
                _state = message.State;
                _moving = message.Moving;
                _speed = message.Amount;
                break;
            case MessageKind.Punch:
                _punched = true;
                break;
            case MessageKind.Barrel:
                _released = true;
                break;
            case MessageKind.Hurt:
                _view.Flash();
                break;
        }
    }

    private void Update()
    {
        if (_failed || _view == null)
        {
            return;
        }

        try
        {
            Step(Time.deltaTime);
        }
        catch (Exception e)
        {
            _failed = true;
            _monster.Log.LogError($"The copy of the host's monster stopped after an error: {e}");
        }
    }

    private void Step(float deltaTime)
    {
        _silence += deltaTime;
        if (_silence > Timeout && _body == null)
        {
            _monster.Log.LogInfo("No news from the host's monster: removing its copy.");
            Destroy(gameObject);
            return;
        }

        if (_body != null)
        {
            _body.Pose(transform, deltaTime); // the game itself keeps the body in step with the host's
        }
        else
        {
            float blend = 1f - Mathf.Exp(-FollowRate * deltaTime);
            bool teleported = (transform.position - _position).sqrMagnitude > TeleportDistance * TeleportDistance;
            transform.SetPositionAndRotation(
                teleported ? _position : Vector3.Lerp(transform.position, _position, blend),
                Quaternion.Slerp(transform.rotation, _rotation, blend));
        }

        bool changed = _state != _shown;
        _shown = _state;
        var tick = new MonsterTick(
            _state, changed, _speed,
            attackStarted: changed && _state == MonsterState.Attack,
            punchLanded: _punched,
            newWanderDestination: false,
            throwStarted: changed && _state == MonsterState.Throw,
            throwReleased: _released);
        _punched = false;
        _released = false;
        _view.Update(tick, _moving, deltaTime);
    }

    private void OnDestroy() => _view?.Stop();
}
