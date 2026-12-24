using System;
using System.Collections.Generic;
using System.Linq;

namespace ExoticEnemies.Core.Singing;

/// <summary>Picks the next song at random, never the same one twice in a row unless it is the only one allowed.</summary>
public sealed class SongPicker
{
    private readonly Func<int, int> _random;
    private string _last = "";

    /// <param name="random">Returns a number from 0 up to, but not including, its argument.</param>
    public SongPicker(Func<int, int> random)
    {
        _random = random;
    }

    /// <summary>Returns the next song, or null when none is allowed.</summary>
    public Melody? Next(IReadOnlyList<Melody> songs, Func<string, bool> isAllowed)
    {
        List<Melody> allowed = songs.Where(song => isAllowed(song.Id)).ToList();
        if (allowed.Count == 0)
        {
            return null;
        }

        if (allowed.Count > 1)
        {
            allowed.RemoveAll(song => song.Id == _last);
        }

        Melody next = allowed[_random(allowed.Count)];
        _last = next.Id;
        return next;
    }
}
