using System;
using UnityEngine;

namespace MonsterKit;

/// <summary>Passes the noises the game reports to its own monsters on to ours. See <see cref="EnemyDirectorPatch"/>.</summary>
internal static class MonsterNoise
{
    /// <summary>Position and the radius within which the noise can be heard.</summary>
    public static event Action<Vector3, float>? Heard;

    public static void Raise(Vector3 position, float radius) => Heard?.Invoke(position, radius);
}
