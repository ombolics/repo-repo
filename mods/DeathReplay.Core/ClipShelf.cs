using System.Collections.Generic;
using System.Linq;

namespace DeathReplay.Core;

/// <summary>The clips of the last level by player, each numbered as that player's first, second, ... death.</summary>
public sealed class ClipShelf<T>
{
    private readonly List<ShelvedClip<T>> _clips = new();
    private readonly Dictionary<string, int> _deaths = new();

    /// <summary>All clips, in the order they happened.</summary>
    public IReadOnlyList<ShelvedClip<T>> Clips => _clips;

    /// <summary>Grows with every change, so a menu can tell that it is out of date.</summary>
    public int Version { get; private set; }

    /// <summary>Adds a clip and drops the oldest ones over the limit. Numbers do not shift when a clip is dropped.</summary>
    public void Add(string player, T clip, int limit)
    {
        _deaths.TryGetValue(player, out int deaths);
        _deaths[player] = ++deaths;
        _clips.Add(new ShelvedClip<T>(player, deaths, clip));
        if (_clips.Count > limit)
        {
            _clips.RemoveRange(0, _clips.Count - limit);
        }

        Version++;
    }

    /// <summary>One group per player, in the order of their first remaining death.</summary>
    public List<List<ShelvedClip<T>>> ByPlayer() => _clips.GroupBy(c => c.Player).Select(g => g.ToList()).ToList();

    public void Clear()
    {
        _clips.Clear();
        _deaths.Clear();
        Version++;
    }
}

public sealed class ShelvedClip<T>
{
    public ShelvedClip(string player, int number, T clip)
    {
        Player = player;
        Number = number;
        Clip = clip;
    }

    public string Player { get; }

    public int Number { get; }

    public T Clip { get; }
}
