using System;

namespace MonsterKit.Core;

/// <summary>
/// Whether the monster can see a target, from plain numbers the plugin measures (distance, angle, whether a ray to the target
/// is blocked). Modelled on how the game's own monsters see: a view cone for far sight, a smaller all-round radius for things
/// right next to them, and shorter sight for a crouching or crawling target.
/// </summary>
public static class MonsterVision
{
    /// <param name="distance">Distance to the target in metres.</param>
    /// <param name="angleDegrees">Angle between where the monster looks and the direction to the target, 0 to 180.</param>
    /// <param name="lineOfSightClear">No wall or other obstacle between the monster's eyes and the target.</param>
    /// <param name="sightRange">Far sight range (in the view cone).</param>
    /// <param name="closeRange">All-round range: inside it the monster notices the target from any direction.</param>
    /// <param name="viewConeDegrees">Full opening angle of the view cone.</param>
    /// <param name="sightFactor">Multiplier on both ranges for a sneaking target (1 standing, less when crouching or crawling).</param>
    public static bool CanSee(
        float distance,
        float angleDegrees,
        bool lineOfSightClear,
        float sightRange,
        float closeRange,
        float viewConeDegrees,
        float sightFactor = 1f)
    {
        if (!lineOfSightClear || distance < 0f)
        {
            return false;
        }

        float factor = Math.Max(0f, sightFactor);
        if (distance <= Math.Max(0f, closeRange) * factor)
        {
            return true;
        }

        bool inCone = Math.Abs(angleDegrees) <= Math.Max(0f, viewConeDegrees) / 2f;
        return inCone && distance <= Math.Max(0f, sightRange) * factor;
    }

    /// <summary>The sight multiplier for a target's stance.</summary>
    public static float StanceFactor(bool crouching, bool crawling, float crouchFactor, float crawlFactor)
    {
        if (crawling)
        {
            return Math.Max(0f, crawlFactor);
        }

        return crouching ? Math.Max(0f, crouchFactor) : 1f;
    }

    /// <summary>
    /// How long a target has to stay in view before it is noticed: at once when it is right next to the monster, longer when it
    /// sneaks. The game's own monsters count sightings the same way.
    /// </summary>
    public static float DetectionTime(
        float distance, float closeRange, bool crouching, bool crawling, float standing, float crouched, float crawled)
    {
        if (distance <= closeRange)
        {
            return 0f;
        }

        return Math.Max(0f, crawling ? crawled : (crouching ? crouched : standing));
    }
}
