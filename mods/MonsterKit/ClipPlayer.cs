using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MonsterKit;

/// <summary>
/// Plays animation clips on a spawned model. Legacy clips go through an <see cref="Animation"/> component, all others through a
/// <see cref="PlayableGraph"/> on an Animator. Clips are used straight from the bundle, so it does not matter which component the
/// importer put on the prefab. Keeps its own clock so callers can ask whether a one-shot clip has finished.
/// </summary>
internal sealed class ClipPlayer
{
    private const float LegacyCrossFade = 0.15f;

    private readonly GameObject _root;
    private Animation? _animation;
    private PlayableGraph _graph;
    private AnimationClipPlayable _playable;

    private AnimationClip? _clip;
    private bool _loop;
    private float _speed = 1f;
    private float _elapsed;

    public ClipPlayer(GameObject root)
    {
        _root = root;
    }

    /// <summary>A one-shot clip has played to its end (always false for looping clips).</summary>
    public bool IsFinished => _clip != null && !_loop && _elapsed >= _clip.length;

    /// <summary>A looping clip wrapped around during the last <see cref="Tick"/>.</summary>
    public bool CompletedLoop { get; private set; }

    public string? CurrentName => _clip != null ? _clip.name : null;

    public void Play(AnimationClip clip, bool loop, float speed = 1f)
    {
        bool sameClip = _clip == clip;
        _clip = clip;
        _loop = loop;
        _speed = Mathf.Max(0.01f, speed);
        _elapsed = 0f;
        CompletedLoop = false;

        if (clip.legacy)
        {
            DestroyGraph();
            if (!_root.TryGetComponent(out Animation animation))
            {
                animation = _root.AddComponent<Animation>();
            }

            _animation = animation;
            if (animation.GetClip(clip.name) == null)
            {
                animation.AddClip(clip, clip.name);
            }

            AnimationState state = animation[clip.name];
            state.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            state.speed = _speed;
            if (!sameClip || !loop)
            {
                state.time = 0f;
            }

            animation.CrossFade(clip.name, LegacyCrossFade);
        }
        else
        {
            if (_animation != null)
            {
                _animation.Stop();
            }

            DestroyGraph();
            if (!_root.TryGetComponent(out Animator animator))
            {
                animator = _root.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;

            _graph = PlayableGraph.Create("MonsterKit");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _playable = AnimationClipPlayable.Create(_graph, clip);
            _playable.SetSpeed(_speed);
            AnimationPlayableOutput.Create(_graph, "MonsterKit", animator).SetSourcePlayable(_playable);
            _graph.Play();
        }
    }

    /// <summary>Changes the speed of the clip that is playing, without restarting it.</summary>
    public void SetSpeed(float speed)
    {
        _speed = Mathf.Max(0.01f, speed);
        if (_clip == null)
        {
            return;
        }

        if (_clip.legacy && _animation != null)
        {
            _animation[_clip.name].speed = _speed;
        }
        else if (_graph.IsValid() && _playable.IsValid())
        {
            _playable.SetSpeed(_speed);
        }
    }

    /// <summary>Advances the clock and rewinds looping graph clips (a graph runs a clip once unless told otherwise).</summary>
    public void Tick(float deltaTime)
    {
        CompletedLoop = false;
        if (_clip == null)
        {
            return;
        }

        _elapsed += deltaTime * _speed;
        if (_loop && _clip.length > 0f && _elapsed >= _clip.length)
        {
            _elapsed %= _clip.length;
            CompletedLoop = true;
            if (_graph.IsValid() && _playable.IsValid())
            {
                _playable.SetTime(_elapsed);
            }
        }
        else if (!_loop && _graph.IsValid() && _playable.IsValid() && _elapsed >= _clip.length)
        {
            // Hold the last pose instead of letting the graph run past the end.
            _playable.SetTime(_clip.length);
            _playable.SetSpeed(0f);
        }
    }

    public void Stop()
    {
        if (_animation != null)
        {
            _animation.Stop();
        }

        DestroyGraph();
        _clip = null;
    }

    private void DestroyGraph()
    {
        if (_graph.IsValid())
        {
            _graph.Destroy();
        }
    }
}
