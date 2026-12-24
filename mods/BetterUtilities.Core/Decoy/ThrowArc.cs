using System;
using System.Collections.Generic;

namespace BetterUtilities.Core.Decoy;

/// <summary>
/// The path of a thrown decoy. Steps the same way as the game's physics (speed first, then position, in fixed steps), so that
/// the line the player aims with is the line the decoy flies.
/// </summary>
public static class ThrowArc
{
    /// <summary>Fills <paramref name="points"/> with the path, starting at <paramref name="origin"/>.</summary>
    /// <param name="points">Cleared first; a list so that aiming does not allocate every frame.</param>
    /// <param name="origin">Where the decoy leaves the hand.</param>
    /// <param name="velocity">Launch velocity in m/s.</param>
    /// <param name="gravity">Gravity along the up axis, negative for down.</param>
    /// <param name="fixedStep">Length of a physics step in seconds.</param>
    /// <param name="stepsPerPoint">How many physics steps lie between two points.</param>
    /// <param name="maxTime">Longest flight to follow, in seconds.</param>
    public static void Trace(
        List<Point3> points, Point3 origin, Point3 velocity, float gravity, float fixedStep, int stepsPerPoint, float maxTime)
    {
        points.Clear();
        points.Add(origin);
        float step = Math.Max(0.001f, fixedStep);
        int steps = (int)(maxTime / step);
        int every = Math.Max(1, stepsPerPoint);
        Point3 position = origin;
        for (int i = 1; i <= steps; i++)
        {
            velocity = new Point3(velocity.X, velocity.Y + (gravity * step), velocity.Z);
            position += velocity * step;
            if (i % every == 0)
            {
                points.Add(position);
            }
        }
    }
}
