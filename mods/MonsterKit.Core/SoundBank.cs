using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterKit.Core;

/// <summary>
/// Chooses a sound file for a <see cref="SoundCue"/> from the names of the files that are available, by name fragments
/// (case-insensitive, with fallbacks), like <see cref="ClipMatcher"/> does for animations. When several files fit, they are
/// picked at random but never the same one twice in a row. Never throws: a cue without a file gives null.
/// </summary>
public sealed class SoundBank
{
    private static readonly SoundCue[] _singleCues =
    {
        SoundCue.Idle, SoundCue.Alert, SoundCue.Footstep, SoundCue.AttackSwing,
        SoundCue.PunchHit, SoundCue.ThrowStart, SoundCue.ThrowRelease, SoundCue.Death,
        SoundCue.Hurt,
    };

    private readonly IRandomSource _random;
    private readonly Dictionary<SoundCue, string[]> _candidates = new Dictionary<SoundCue, string[]>();
    private readonly Dictionary<SoundCue, string> _last = new Dictionary<SoundCue, string>();

    public SoundBank(IEnumerable<string>? names, IRandomSource random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));

        string[] all = (names ?? Enumerable.Empty<string>())
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _candidates[SoundCue.Idle] = Match(all, _noWords, new[] { "idle", "growl", "breath", "grunt", "mumble" }, new[] { "ambient", "voice" });
        _candidates[SoundCue.Alert] = Match(all, _noWords, new[] { "alert", "roar", "scream", "shout", "aggro", "notice", "spot" }, new[] { "growl" });
        _candidates[SoundCue.Footstep] = Match(all, _noWords, new[] { "step", "foot" }, new[] { "walk", "stomp" });
        _candidates[SoundCue.AttackSwing] = Match(all, new[] { "hit", "impact" }, new[] { "swing", "whoosh", "swipe", "swoosh" }, new[] { "attack", "punch" });
        _candidates[SoundCue.PunchHit] = Match(all, new[] { "swing", "whoosh", "swipe", "swoosh" }, new[] { "hit", "impact", "smack", "thud", "slap" }, new[] { "punch" });
        _candidates[SoundCue.ThrowStart] = Match(all, new[] { "release", "launch" }, new[] { "throw", "grunt", "effort", "cast" });
        _candidates[SoundCue.ThrowRelease] = Match(all, _noWords, new[] { "release", "launch", "toss" }, new[] { "whoosh", "swoosh" });
        _candidates[SoundCue.Hurt] = Match(all, _noWords, new[] { "hurt", "pain", "stun" }, new[] { "groan", "scream" }, new[] { "growl" });
        _candidates[SoundCue.Death] = Match(all, _noWords, new[] { "death", "die", "dead" }, new[] { "pain", "groan" });
    }

    /// <summary>Cues for which no file fits; worth a line in the log so that the person adding sounds knows what is silent.</summary>
    public IReadOnlyList<SoundCue> Missing => _singleCues.Where(c => _candidates[c].Length == 0).ToArray();

    /// <summary>The file name (without extension, as given) for a single cue, or null if none fits. Combined flags give null.</summary>
    public string? Pick(SoundCue cue)
    {
        if (!_candidates.TryGetValue(cue, out string[]? list) || list.Length == 0)
        {
            return null;
        }

        string chosen = list[0];
        if (list.Length > 1)
        {
            _last.TryGetValue(cue, out string? previous);
            string[] pool = previous == null ? list : list.Where(n => !string.Equals(n, previous, StringComparison.OrdinalIgnoreCase)).ToArray();
            int index = (int)(_random.NextFloat() * pool.Length);
            chosen = pool[Math.Min(Math.Max(index, 0), pool.Length - 1)];
        }

        _last[cue] = chosen;
        return chosen;
    }

    private static readonly string[] _noWords = Array.Empty<string>();

    private static string[] Match(string[] names, string[] excluded, params string[][] tiers)
    {
        foreach (string[] tier in tiers)
        {
            string[] found = names
                .Where(n => tier.Any(f => Contains(n, f)) && !excluded.Any(f => Contains(n, f)))
                .ToArray();
            if (found.Length > 0)
            {
                return found;
            }
        }

        return Array.Empty<string>();
    }

    private static bool Contains(string name, string fragment) => name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
}
