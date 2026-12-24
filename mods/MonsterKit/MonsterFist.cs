using UnityEngine;

namespace MonsterKit;

/// <summary>
/// The punch as the game does it: a <c>HurtCollider</c> that exists for a moment in front of the monster. It takes the health,
/// knocks the player over and pushes them, and is stopped by walls. Each player's own game applies it to that player, so it has
/// to be created on every machine.
/// </summary>
internal static class MonsterFist
{
    private const float Lifetime = 0.2f;
    private const float ChestHeight = 1f;
    private const int IgnoreRaycastLayer = 2;

    public static void Strike(Vector3 feet, Vector3 forward, float reach, int damage, float tumbleForce, float tumbleTime, Enemy? owner = null)
    {
        // Built inactive: HurtCollider reads its collider and starts checking the moment it becomes active.
        var fist = new GameObject("MonsterKit fist") { layer = IgnoreRaycastLayer };
        fist.SetActive(false);
        fist.transform.SetPositionAndRotation(
            feet + (Vector3.up * ChestHeight) + (forward * (reach * 0.5f)),
            Quaternion.LookRotation(forward));

        SphereCollider sphere = fist.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = Mathf.Max(0.6f, (reach * 0.5f) + 0.3f);

        HurtCollider hurt = fist.AddComponent<HurtCollider>();
        hurt.enemyHost = owner; // who the game blames for it
        hurt.playerLogic = true;
        hurt.playerKill = false; // the component's default is to kill outright
        hurt.playerDamage = damage;
        hurt.playerDamageCooldown = 1f; // longer than the fist exists: one hit per player
        hurt.playerRayCast = true;
        hurt.playerTumbleForce = tumbleForce;
        hurt.playerTumbleTorque = tumbleForce;
        hurt.playerTumbleTime = tumbleTime;
        hurt.playerHitForce = tumbleForce;

        // Loose objects in the way are left alone; ObstaclePusher deals with doors. Other monsters are never hit.
        hurt.physLogic = false;
        hurt.physDestroy = false;
        hurt.physHingeDestroy = false;
        hurt.enemyLogic = false;
        hurt.enemyKill = false;
        hurt.enemyStun = false;

        hurt.hasTimer = true;
        hurt.timer = Lifetime;
        hurt.destroyOnTimerEnd = true;
        fist.SetActive(true);
    }
}
