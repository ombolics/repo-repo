using System;
using System.Collections.Generic;

namespace DeathReplay.Core;

/// <summary>Plays clips one after the other with a short title before each. Tells what to show at a moment.</summary>
public sealed class Screening
{
    private readonly double[] _lengths;
    private readonly double _title;

    public Screening(IReadOnlyCollection<double> clipLengths, double titleSeconds)
    {
        _lengths = new double[clipLengths.Count];
        int i = 0;
        foreach (double length in clipLengths)
        {
            _lengths[i++] = Math.Max(0, length);
        }

        _title = Math.Max(0, titleSeconds);
    }

    /// <summary>
    /// Which clip is on at <paramref name="elapsed"/> seconds, and how far in. A negative position is the title before the clip.
    /// Returns false when the screening is over.
    /// </summary>
    public bool TryGet(double elapsed, out int clip, out double position)
    {
        double start = 0;
        for (clip = 0; clip < _lengths.Length; clip++)
        {
            double length = _title + _lengths[clip];
            if (elapsed < start + length)
            {
                position = elapsed - start - _title;
                return true;
            }

            start += length;
        }

        clip = -1;
        position = 0;
        return false;
    }

    /// <summary>Index of the last frame that is due at <paramref name="position"/>; the first one if none is due yet, -1 if there are none.</summary>
    public static int FrameAt(IReadOnlyList<double> frameTimes, double position)
    {
        int low = 0;
        int high = frameTimes.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (frameTimes[middle] <= position)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return frameTimes.Count == 0 ? -1 : low;
    }
}
