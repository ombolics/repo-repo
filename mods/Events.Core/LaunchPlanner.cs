using System;
using System.Collections.Generic;

namespace Events.Core;

/// <summary>Initial velocity of one thrown item, in metres per second (Y is up).</summary>
public readonly struct Launch
{
    public Launch(float vx, float vy, float vz)
    {
        Vx = vx;
        Vy = vy;
        Vz = vz;
    }

    public float Vx { get; }

    public float Vy { get; }

    public float Vz { get; }

    public float HorizontalSpeed => (float)Math.Sqrt((Vx * Vx) + (Vz * Vz));

    /// <summary>Where the item lands on flat ground at the launch height, ignoring drag and bounces.</summary>
    public float LandingDistance(float gravity) => HorizontalSpeed * 2f * Vy / gravity;
}

/// <summary>
/// Turns "N items over a ring between two radii" into launch velocities. The squad must spread out, so the landing
/// spots are spread evenly over the ring area instead of piling up under the fountain.
/// </summary>
public static class LaunchPlanner
{
    public const float DefaultGravity = 9.81f;

    public static IReadOnlyList<Launch> Plan(int count, float minRadius, float maxRadius, float launchSpeedUp, int seed, float gravity = DefaultGravity)
    {
        if (count <= 0)
        {
            return Array.Empty<Launch>();
        }

        float up = Math.Max(0.5f, launchSpeedUp);
        float g = gravity > 0f ? gravity : DefaultGravity;
        float inner = Math.Max(0f, minRadius);
        float outer = Math.Max(inner, maxRadius);
        float flightTime = 2f * up / g;

        var rng = new Random(seed);
        var launches = new Launch[count];
        float angleOffset = (float)(rng.NextDouble() * Math.PI * 2);

        for (int i = 0; i < count; i++)
        {
            // Even angles with a little jitter, so the ring is covered and the pattern is not a perfect star.
            double angle = angleOffset + (i + (rng.NextDouble() * 0.6) - 0.3) * (Math.PI * 2 / count);

            // sqrt keeps the landing density uniform over the ring area (not clustered near the inner edge).
            double r2 = (inner * inner) + (rng.NextDouble() * ((outer * outer) - (inner * inner)));
            float distance = (float)Math.Sqrt(r2);
            float horizontal = distance / flightTime;

            launches[i] = new Launch(
                (float)Math.Cos(angle) * horizontal,
                up,
                (float)Math.Sin(angle) * horizontal);
        }

        return launches;
    }
}
