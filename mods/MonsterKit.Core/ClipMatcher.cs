using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterKit.Core;

/// <summary>
/// Chooses the animation clip for a monster state from whatever clips the model has. Names are matched case-insensitively by
/// fragments, with fallbacks, so a model with similar but not identical clip names still works. Never throws: a state without a
/// matching clip yields null and the caller keeps its current pose.
/// </summary>
public sealed class ClipMatcher
{
    // Shorter than this is treated as "no real animation" (additive pose clips come out at 0 s).
    private const float MinimumLength = 0.05f;

    private readonly ClipInfo[] _playable;
    private readonly Dictionary<MonsterState, ClipInfo[]> _candidates = new Dictionary<MonsterState, ClipInfo[]>();
    private readonly Dictionary<MonsterState, int> _rotation = new Dictionary<MonsterState, int>();

    public ClipMatcher(IEnumerable<ClipInfo>? clips)
    {
        ClipInfo[] playable = (clips ?? Enumerable.Empty<ClipInfo>())
            .Where(c => !string.IsNullOrWhiteSpace(c.Name) && c.Length >= MinimumLength && !Contains(c.Name, "additive"))
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        _playable = playable;

        // Each state lists tiers of name fragments; the first tier that matches anything wins. "Passive" is a stance, not a swing.
        _candidates[MonsterState.Idle] = Match(playable, new[] { "idle" }, new[] { "stand", "wait", "breath", "rest" });
        _candidates[MonsterState.Wander] = Match(playable, new[] { "walk" }, new[] { "run" }, new[] { "move", "locomotion", "jog", "sprint" });
        _candidates[MonsterState.Search] = _candidates[MonsterState.Wander];
        _candidates[MonsterState.Investigate] = _candidates[MonsterState.Wander];
        _candidates[MonsterState.Leave] = _candidates[MonsterState.Wander];
        _candidates[MonsterState.Chase] = Match(playable, new[] { "run" }, new[] { "sprint", "jog" }, new[] { "walk", "move", "locomotion" });
        _candidates[MonsterState.BackAway] = _candidates[MonsterState.Chase];
        _candidates[MonsterState.Notice] = Match(playable, new[] { "notice", "alert", "roar" }, new[] { "taunt", "threat", "laugh" }, new[] { "idle" });
        _candidates[MonsterState.Stunned] = Match(playable, new[] { "stun", "dizzy", "daze" }, new[] { "hurt", "flinch", "stagger", "knock" }, new[] { "idle" });
        _candidates[MonsterState.Attack] = MatchExcluding(playable, new[] { "passive" }, new[] { "attack" }, new[] { "punch", "strike", "hit", "slash", "swing", "melee" });

        _candidates[MonsterState.Demand] = Match(playable, new[] { "listen" }, new[] { "taunt", "laugh" }, new[] { "idle" });

        // Throw does not rotate and takes only the first match: sets of numbered spell clips usually hold wind-up and loop parts.
        _candidates[MonsterState.Throw] = Match(playable, new[] { "throw", "toss", "hurl" }, new[] { "cast", "spell", "channel" }, new[] { "taunt" });
        _candidates[MonsterState.Dead] = Match(playable, new[] { "death", "die", "dead" });
    }

    /// <summary>
    /// The clip for <paramref name="state"/>, or null if the model has none. Idle and Attack rotate through all their
    /// candidates on every call (Idle1, Idle2, Idle3, Idle1, ...; Attack1, Attack2, Attack1, ...); the other states always
    /// give the same clip.
    /// </summary>
    public ClipChoice? Pick(MonsterState state)
    {
        if (!_candidates.TryGetValue(state, out ClipInfo[]? list) || list.Length == 0)
        {
            return null;
        }

        int index = 0;
        if (state == MonsterState.Idle || state == MonsterState.Attack)
        {
            _rotation.TryGetValue(state, out int next);
            index = next % list.Length;
            _rotation[state] = index + 1;
        }

        return ToChoice(state, list[index]);
    }

    /// <summary>
    /// Forces one clip for a state, by exact name (case-insensitive). An empty name, or one that matches no playable clip,
    /// leaves the automatic choice alone. Returns whether the override was applied.
    /// </summary>
    public bool Override(MonsterState state, string? clipName)
    {
        if (string.IsNullOrWhiteSpace(clipName))
        {
            return false;
        }

        ClipInfo[] match = _playable.Where(c => string.Equals(c.Name, clipName!.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (match.Length == 0)
        {
            return false;
        }

        _candidates[state] = match;
        return true;
    }

    /// <summary>The clip <see cref="Pick"/> would return for a state that does not rotate, without advancing any rotation.</summary>
    public ClipChoice? Peek(MonsterState state)
    {
        return _candidates.TryGetValue(state, out ClipInfo[]? list) && list.Length > 0 ? ToChoice(state, list[0]) : null;
    }

    /// <summary>
    /// Playback speed multiplier. The walking states (wander, search, investigate, leave) have no clip of their own on many models
    /// and reuse the run clip; then it is played slower in proportion to the speeds so that the feet do not slide. Everything
    /// else plays at normal speed.
    /// </summary>
    public float PlaybackSpeed(MonsterState state, ClipChoice? choice, float wanderSpeed, float chaseSpeed)
    {
        bool walks = state == MonsterState.Wander || state == MonsterState.Search
            || state == MonsterState.Investigate || state == MonsterState.Leave;
        if (!walks || choice == null || chaseSpeed <= 0f || wanderSpeed <= 0f)
        {
            return 1f;
        }

        ClipChoice? chase = Peek(MonsterState.Chase);
        if (chase == null || !string.Equals(chase.Name, choice.Name, StringComparison.OrdinalIgnoreCase))
        {
            return 1f;
        }

        float ratio = wanderSpeed / chaseSpeed;
        return ratio < 0.25f ? 0.25f : (ratio > 1f ? 1f : ratio);
    }

    private static ClipChoice ToChoice(MonsterState state, ClipInfo clip)
    {
        bool once = state == MonsterState.Attack || state == MonsterState.Throw || state == MonsterState.Dead
            || state == MonsterState.Notice;
        return new ClipChoice(clip.Name, clip.Length, !once);
    }

    private static ClipInfo[] Match(ClipInfo[] clips, params string[][] tiers) => MatchExcluding(clips, Array.Empty<string>(), tiers);

    private static ClipInfo[] MatchExcluding(ClipInfo[] clips, string[] excluded, params string[][] tiers)
    {
        foreach (string[] tier in tiers)
        {
            ClipInfo[] found = clips
                .Where(c => tier.Any(fragment => Contains(c.Name, fragment)) && !excluded.Any(fragment => Contains(c.Name, fragment)))
                .ToArray();
            if (found.Length > 0)
            {
                return found;
            }
        }

        return Array.Empty<ClipInfo>();
    }

    private static bool Contains(string name, string fragment) => name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
}
