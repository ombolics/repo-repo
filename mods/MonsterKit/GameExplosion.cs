using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Plays the game's own explosion (fire, smoke, light, sound, camera shake) with its damage and knockback collider, through
/// <c>ParticleScriptExplosion.Spawn</c> which the game's grenades use. The effect is created locally, so only this player sees
/// and feels it. It needs an <c>ExplosionPreset</c> asset, which we borrow from a game object that already has one.
/// </summary>
internal static class GameExplosion
{
    // Looked up at run time: the game adds optional parameters to Spawn between versions, and the released plugin is compiled
    // against older reference assemblies (GameLibs), so a direct call would throw MissingMethodException.
    private static readonly MethodInfo Spawn = typeof(ParticleScriptExplosion).GetMethod(nameof(ParticleScriptExplosion.Spawn))!;

    private static ParticleScriptExplosion? _spawner;
    private static bool _warned;

    // Hurt colliders of the monster's own explosions, by instance id, so that its barrels do not hurt or stun it.
    private static readonly HashSet<int> Own = new HashSet<int>();

    public static bool IsOwn(HurtCollider hurt) => Own.Contains(hurt.GetInstanceID());

    /// <summary>Returns false (and logs once) if the game has no explosion preset loaded to borrow.</summary>
    public static bool TrySpawn(Vector3 position, float size, int playerDamage, float force)
    {
        ParticleScriptExplosion? spawner = GetSpawner();
        if (spawner == null)
        {
            if (!_warned)
            {
                _warned = true;
                MonsterHost.Log.LogWarning("No explosion preset found in the loaded game assets: the barrel lands without exploding.");
            }

            return false;
        }

        // Enemy damage 0: the monster's barrel must not hurt the game's real monsters.
        object?[] arguments = Spawn.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
        arguments[0] = position;
        arguments[1] = size;
        arguments[2] = playerDamage;
        arguments[3] = 0;
        arguments[4] = force;
        var explosion = (ParticlePrefabExplosion?)Spawn.Invoke(spawner, arguments);
        if (explosion != null && explosion.HurtCollider != null)
        {
            Own.Add(explosion.HurtCollider.GetInstanceID());
        }

        return true;
    }

    private static ParticleScriptExplosion? GetSpawner()
    {
        if (_spawner != null)
        {
            return _spawner;
        }

        // A preset is a loaded asset: take the one a grenade or explosive valuable in the level already points at.
        ExplosionPreset? preset = Object.FindObjectsByType<ParticleScriptExplosion>(FindObjectsSortMode.None)
            .Select(p => p.explosionPreset)
            .FirstOrDefault(p => p != null);
        if (preset == null)
        {
            preset = Resources.FindObjectsOfTypeAll<ExplosionPreset>().FirstOrDefault();
        }

        if (preset == null)
        {
            return null;
        }

        var holder = new GameObject("MonsterKit explosion");
        Object.DontDestroyOnLoad(holder);
        _spawner = holder.AddComponent<ParticleScriptExplosion>();
        _spawner.explosionPreset = preset;
        return _spawner;
    }
}
