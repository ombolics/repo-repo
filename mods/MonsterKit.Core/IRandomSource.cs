using System;

namespace MonsterKit.Core;

/// <summary>Where the brain gets its randomness from, so tests can script it.</summary>
public interface IRandomSource
{
    /// <summary>A value in [0, 1).</summary>
    float NextFloat();
}

/// <summary>The real thing: backed by <see cref="Random"/>.</summary>
public sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;

    public SystemRandomSource()
        : this(new Random())
    {
    }

    public SystemRandomSource(int seed)
        : this(new Random(seed))
    {
    }

    private SystemRandomSource(Random random)
    {
        _random = random;
    }

    public float NextFloat() => (float)_random.NextDouble();
}
