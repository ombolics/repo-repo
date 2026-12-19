using System;

namespace Events.Core;

/// <summary>When each item of the geyser is thrown: evenly over a window, with jitter so it does not tick like a metronome.</summary>
public static class SpawnSchedule
{
    /// <summary>
    /// Seconds after the start at which each of <paramref name="count"/> items is thrown, ascending, all within
    /// [0, <paramref name="windowSeconds"/>). The window is split into one slot per item; each item lands somewhere in its slot.
    /// </summary>
    public static float[] Plan(int count, float windowSeconds, int seed)
    {
        if (count <= 0)
        {
            return Array.Empty<float>();
        }

        float window = Math.Max(0f, windowSeconds);
        float slot = window / count;
        var rng = new Random(seed);
        var times = new float[count];

        for (int i = 0; i < count; i++)
        {
            // The 0.999 keeps the last item strictly inside the window despite float rounding.
            times[i] = (i + ((float)rng.NextDouble() * 0.999f)) * slot;
        }

        return times;
    }

    /// <summary>How long the thrown items stay in the air: up and down again at the given gravity.</summary>
    public static float AirTime(float launchSpeedUp, float gravity)
    {
        return gravity > 0f ? 2f * Math.Max(0f, launchSpeedUp) / gravity : 0f;
    }
}
