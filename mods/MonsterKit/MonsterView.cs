using System;
using System.Collections.Generic;
using System.Linq;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// What the monster looks and sounds like: picks and plays the animation for its state, makes its noises, flashes red when
/// hurt. Shared by the thinking monster (<see cref="MonsterController"/>) and the copies other players see
/// (<see cref="MonsterPuppet"/>).
/// </summary>
internal sealed class MonsterView
{
    private const float FlashTime = 0.35f;

    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private readonly MonsterContext _monster;
    private readonly MonsterConfig _config;
    private readonly ClipMatcher _matcher;
    private readonly ClipPlayer _player;
    private readonly MonsterAudio _audio;
    private readonly Transform _transform;
    private readonly Renderer[] _renderers;
    private readonly MaterialPropertyBlock _tint = new MaterialPropertyBlock();
    private readonly Dictionary<string, AnimationClip> _clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<MonsterState> _warnedMissingClip = new HashSet<MonsterState>();

    private readonly StrideSync _stride = new StrideSync();

    private MonsterState? _animKey;
    private Vector3 _lastPosition;
    private float _flash;

    public MonsterView(GameObject model, IEnumerable<AnimationClip> clips, MonsterContext monster, SoundLibrary sounds)
    {
        MonsterConfig config = monster.Config;
        _monster = monster;
        _config = config;
        _transform = model.transform;
        _renderers = model.GetComponentsInChildren<Renderer>(true);
        _audio = new MonsterAudio(sounds, monster);

        AnimationClip[] all = clips.Where(c => c != null).ToArray();
        foreach (AnimationClip clip in all)
        {
            _clips[clip.name] = clip;
        }

        _matcher = new ClipMatcher(all.Select(c => new ClipInfo(c.name, c.length)));
        _matcher.Override(MonsterState.Throw, config.ThrowClip.Value);
        _matcher.Override(MonsterState.Notice, config.NoticeClip.Value);
        _matcher.Override(MonsterState.Stunned, monster.Definition.GameEnemy?.StunClip);
        _matcher.Override(MonsterState.Stunned, config.StunClip.Value);
        _player = new ClipPlayer(model);

        _lastPosition = _transform.position;
        PlayFor(MonsterState.Idle);
    }

    /// <summary>Length in seconds of the attack animation that was started last, at its playback speed.</summary>
    public float AttackDuration { get; private set; } = 1f;

    /// <summary>Length in seconds of the throw animation that was started last, at its playback speed.</summary>
    public float ThrowDuration { get; private set; } = 1f;

    public void Update(MonsterTick tick, bool moving, float deltaTime)
    {
        // Standing in reach during the cooldown, or having arrived somewhere, looks like idling, not running in place.
        MonsterState key = tick.State;
        if (!moving && IsWalkingState(key))
        {
            key = MonsterState.Idle;
        }

        _player.Tick(deltaTime);

        bool rotateIdle = key == MonsterState.Idle && _animKey == MonsterState.Idle && _player.CompletedLoop;
        if (_animKey != key || rotateIdle)
        {
            PlayFor(key);
            _stride.Restart(tick.MoveSpeed);
        }

        FollowTheGround(key, deltaTime);
        _audio.Update(tick, moving, deltaTime, _transform);
        UpdateFlash(deltaTime);
    }

    public void Flash() => _flash = FlashTime;

    public void Stop() => _player.Stop();

    private static bool IsWalkingState(MonsterState state)
    {
        switch (state)
        {
            case MonsterState.Chase:
            case MonsterState.Wander:
            case MonsterState.Search:
            case MonsterState.Investigate:
            case MonsterState.BackAway:
            case MonsterState.Leave:
                return true;
            default:
                return false;
        }
    }

    private void FollowTheGround(MonsterState key, float deltaTime)
    {
        Vector3 step = _transform.position - _lastPosition;
        _lastPosition = _transform.position;
        step.y = 0f;

        bool runs = key == MonsterState.Chase || key == MonsterState.BackAway;
        float clipSpeed = runs ? _config.RunClipSpeed.Value : _config.WalkClipSpeed.Value;
        if (IsWalkingState(key) && clipSpeed > 0f)
        {
            _player.SetSpeed(_stride.Update(step.magnitude, deltaTime, clipSpeed));
        }
    }

    private void PlayFor(MonsterState key)
    {
        _animKey = key;

        ClipChoice? choice = _matcher.Pick(key);
        if (choice == null || !_clips.TryGetValue(choice.Name, out AnimationClip clip))
        {
            if (_warnedMissingClip.Add(key))
            {
                _monster.Log.LogWarning($"No animation clip matches the {key} state; the model keeps its current pose for it.");
            }

            return;
        }

        float slowSpeed = key == MonsterState.Wander ? _config.WanderSpeed.Value : _config.SearchSpeed.Value;
        float speed = _matcher.PlaybackSpeed(key, choice, slowSpeed, _config.ChaseSpeed.Value);
        if (key == MonsterState.Attack)
        {
            AttackDuration = clip.length / speed;
        }
        else if (key == MonsterState.Throw)
        {
            ThrowDuration = clip.length / speed;
        }

        _player.Play(clip, choice.Loop, speed);
    }

    private void UpdateFlash(float deltaTime)
    {
        if (_flash <= 0f)
        {
            return;
        }

        _flash -= deltaTime;
        foreach (Renderer renderer in _renderers)
        {
            if (renderer == null)
            {
                continue;
            }

            if (_flash <= 0f)
            {
                renderer.SetPropertyBlock(null);
            }
            else
            {
                _tint.SetColor(ColorProperty, Color.Lerp(Color.white, new Color(1f, 0.15f, 0.1f), _flash / FlashTime));
                renderer.SetPropertyBlock(_tint);
            }
        }
    }
}
