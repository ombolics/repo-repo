using System;

namespace ExampleMod.Core;

/// <summary>
/// Example of game-agnostic mod logic: scales an integer value (e.g. a price or a health pool)
/// by a configurable multiplier. Replace this with the real rules of your mod.
/// </summary>
public static class ValueScaler
{
    public const float MinMultiplier = 0f;
    public const float MaxMultiplier = 10f;

    /// <summary>Scales <paramref name="value"/> by <paramref name="multiplier"/>, rounding to the nearest whole number.</summary>
    /// <remarks>The multiplier is clamped to <see cref="MinMultiplier"/>..<see cref="MaxMultiplier"/>; NaN is treated as 1 (no change).</remarks>
    public static int Scale(int value, float multiplier)
    {
        if (float.IsNaN(multiplier))
        {
            return value;
        }

        float clamped = Math.Min(Math.Max(multiplier, MinMultiplier), MaxMultiplier);
        double scaled = Math.Round(value * (double)clamped, MidpointRounding.AwayFromZero);

        return (int)Math.Min(Math.Max(scaled, int.MinValue), int.MaxValue);
    }
}
