using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

/// <summary>Random source that always returns the same value: 0 picks every minimum, 0.999 nearly every maximum.</summary>
internal sealed class ScriptedRandom : IRandomSource
{
    private readonly float _value;

    public ScriptedRandom(float value)
    {
        _value = value;
    }

    public float NextFloat() => _value;
}
