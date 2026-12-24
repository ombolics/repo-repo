using System;

namespace BetterUtilities.Core.Structures;

/// <summary>How a structure jumps into shape.</summary>
public static class StructureMotion
{
    /// <summary>
    /// How long the platform goes up. Slow enough that it never brakes harder than about gravity, or whoever stands on it would
    /// fly off at the top.
    /// </summary>
    public const float RiseSeconds = 1.4f;

    /// <summary>Share of the platform's height, 0 to 1. Starts and stops softly.</summary>
    public static float Rise(float age)
    {
        float x = Clamp(age / RiseSeconds);
        return x * x * (3f - (2f * x));
    }

    /// <summary>Size of one part, 0 to 1 with a small overshoot; parts further along come later.</summary>
    /// <param name="age">Age of the structure in seconds.</param>
    /// <param name="order">0 for the first part, 1 for the last.</param>
    public static float Pop(float age, float order)
    {
        const float PartSeconds = 0.3f;
        float x = Clamp((age - (Clamp(order) * (StructureLife.UnfoldSeconds - PartSeconds))) / PartSeconds);
        float back = x - 1f;
        return Math.Max(0f, 1f + (back * back * ((2.7f * back) + 1.7f)));
    }

    /// <summary>Turn of the wind-up key in degrees: it whirls while the structure unfolds and runs down with its time.</summary>
    public static float KeyTurn(float age, float seconds)
    {
        float t = Math.Min(age, seconds);
        float start = Math.Min(age, StructureLife.UnfoldSeconds);
        return (700f * (start - (start * start / (2f * StructureLife.UnfoldSeconds)))) + (260f * (t - (t * t / (2f * seconds)))) + (15f * t);
    }

    private static float Clamp(float value) => Math.Min(1f, Math.Max(0f, value));
}
