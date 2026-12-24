using System;

namespace MonsterKit.Core;

/// <summary>
/// Plays a walk or run clip as fast as the body really covers ground, so that the feet do not slide: while it speeds up, turns a
/// corner or is held up by something, too.
/// </summary>
public sealed class StrideSync
{
    // Slower than this looks frozen, faster looks like a film on fast forward; a little sliding is the lesser evil.
    private const float Slowest = 0.2f;
    private const float Fastest = 2f;
    private const float SmoothingTime = 0.1f;

    private float _speed;

    /// <summary>Forgets the measured speed; the next clip starts from the speed the body is meant to have.</summary>
    public void Restart(float expectedSpeed) => _speed = Math.Max(0f, expectedSpeed);

    /// <summary>
    /// Playback speed for a clip whose feet stand still at <paramref name="clipSpeed"/> metres per second, after the body moved
    /// <paramref name="distance"/> metres. 1 if the clip's speed is unknown (0).
    /// </summary>
    public float Update(float distance, float deltaTime, float clipSpeed)
    {
        if (clipSpeed <= 0f)
        {
            return 1f;
        }

        if (deltaTime > 0f)
        {
            float blend = 1f - (float)Math.Exp(-deltaTime / SmoothingTime);
            _speed += ((Math.Max(0f, distance) / deltaTime) - _speed) * blend;
        }

        return Math.Min(Fastest, Math.Max(Slowest, _speed / clipSpeed));
    }
}
