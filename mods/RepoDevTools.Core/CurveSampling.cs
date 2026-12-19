using System;

namespace RepoDevTools.Core;

/// <summary>Where an AnimationCurve is sampled for the dump.</summary>
public static class CurveSampling
{
    public const int DefaultSteps = 10;

    /// <summary>
    /// Evenly spaced x positions 0, 1/steps, ..., 1. Each point is computed as <c>i / steps</c>, so the last point is
    /// exactly 1 and, with 10 steps, the points are the same floats the game uses for multiplier 2 and 3 (levels 10-19, 20-29).
    /// </summary>
    public static float[] Grid(int steps = DefaultSteps)
    {
        if (steps < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(steps), steps, "At least one step is needed.");
        }

        float[] points = new float[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            points[i] = i / (float)steps;
        }

        return points;
    }
}
