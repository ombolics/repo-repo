using System;
using System.Collections.Generic;

namespace DeathReplay.Core;

/// <summary>Remembers the frames of the last few seconds, oldest first, and forgets older ones.</summary>
public sealed class FrameHistory<T>
{
    private readonly Queue<(double Time, T Frame)> _frames = new();
    private readonly double _seconds;

    public FrameHistory(double seconds)
    {
        if (!(seconds > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        _seconds = seconds;
    }

    public int Count => _frames.Count;

    /// <summary>Adds a frame; times must not go backwards.</summary>
    public void Add(double time, T frame)
    {
        _frames.Enqueue((time, frame));
        while (_frames.Peek().Time < time - _seconds)
        {
            _frames.Dequeue();
        }
    }

    /// <summary>The frames from <paramref name="start"/> to <paramref name="end"/>, both included.</summary>
    public List<(double Time, T Frame)> Between(double start, double end)
    {
        var result = new List<(double, T)>();
        foreach ((double time, T frame) in _frames)
        {
            if (time >= start && time <= end)
            {
                result.Add((time, frame));
            }
        }

        return result;
    }

    public void Clear() => _frames.Clear();
}
