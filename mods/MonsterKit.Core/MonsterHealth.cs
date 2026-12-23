using System;
using System.Collections.Generic;

namespace MonsterKit.Core;

/// <summary>The monster's health, plus a short immunity per damage source so that one swing or explosion counts once.</summary>
public sealed class MonsterHealth
{
    private readonly Dictionary<int, float> _immuneTo = new Dictionary<int, float>();
    private readonly bool _invulnerable;

    /// <param name="maximum">Starting health; 0 or less makes the monster invulnerable.</param>
    public MonsterHealth(int maximum)
    {
        _invulnerable = maximum <= 0;
        Current = Math.Max(0, maximum);
    }

    public int Current { get; private set; }

    public bool IsDead => !_invulnerable && Current <= 0;

    /// <summary>Lets the immunities run out.</summary>
    public void Tick(float deltaTime)
    {
        if (_immuneTo.Count == 0)
        {
            return;
        }

        foreach (int source in new List<int>(_immuneTo.Keys))
        {
            float left = _immuneTo[source] - Math.Max(0f, deltaTime);
            if (left <= 0f)
            {
                _immuneTo.Remove(source);
            }
            else
            {
                _immuneTo[source] = left;
            }
        }
    }

    /// <summary>
    /// Registers a hit by <paramref name="sourceId"/>. Returns false, and changes nothing, if the same source hit within the last
    /// <paramref name="immunity"/> seconds or the monster is already dead. A hit without damage (a stun) still returns true.
    /// </summary>
    public bool TryHit(int sourceId, int damage, float immunity)
    {
        if (IsDead || _immuneTo.ContainsKey(sourceId))
        {
            return false;
        }

        if (immunity > 0f)
        {
            _immuneTo[sourceId] = immunity;
        }

        if (!_invulnerable)
        {
            Current = Math.Max(0, Current - Math.Max(0, damage));
        }

        return true;
    }
}

/// <summary>
/// What an object flying into the monster does to it. The game multiplies an impact level (1 to 3) by half the mass and by ten;
/// the speeds that separate the levels are our own.
/// </summary>
public static class ObjectImpact
{
    private const float MinimumSpeed = 2.5f;
    private const float MediumSpeed = 5f;
    private const float HeavySpeed = 8f;

    /// <summary>Damage for an object of <paramref name="mass"/> closing in at <paramref name="speed"/> m/s; 0 = too slow to matter.</summary>
    public static int Damage(float speed, float mass)
    {
        if (!(speed >= MinimumSpeed) || !(mass > 0f))
        {
            return 0;
        }

        int level = speed >= HeavySpeed ? 3 : (speed >= MediumSpeed ? 2 : 1);
        return Math.Max(1, (int)Math.Round(10f * level * mass * 0.5f));
    }

    /// <summary>Whether the object is heavy and fast enough to knock the monster out.</summary>
    public static bool Stuns(float speed, float mass, float stunMass) => speed >= MediumSpeed && mass >= stunMass;
}
