using System;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>One thing that hit the monster.</summary>
internal readonly struct MonsterHit
{
    public MonsterHit(int sourceId, int damage, float stunTime, float immunity, string source)
    {
        SourceId = sourceId;
        Damage = damage;
        StunTime = stunTime;
        Immunity = immunity;
        Source = source;
    }

    public int SourceId { get; }

    public int Damage { get; }

    public float StunTime { get; }

    public float Immunity { get; }

    public string Source { get; }
}

/// <summary>
/// Makes the monster hittable. The game hurts its own monsters from inside <c>HurtCollider</c>, which only knows registered
/// enemies, so this looks from the other side: which active hurt colliders (melee weapons, bullets, explosions) and which
/// flying objects touch the monster's body right now. Host only, like the game's own monster damage.
/// </summary>
internal sealed class MonsterHurtbox : MonoBehaviour
{
    private const float ObjectImmunity = 0.5f;

    private readonly Collider[] _touching = new Collider[128];
    private Action<MonsterHit> _onHit = null!;
    private float _radius;
    private float _height;
    private bool _hurtByObjects;
    private float _objectStunMass;
    private float _objectStunTime;

    public static MonsterHurtbox Attach(Transform monster, float radius, float height, bool hurtByObjects, float objectStunMass, float objectStunTime, Action<MonsterHit> onHit)
    {
        // The layer the game's guns look for. A trigger, so that players and objects are not blocked or launched by it.
        var body = new GameObject("MonsterKit hurtbox") { layer = LayerMask.NameToLayer("Enemy") };
        body.transform.SetParent(monster, false);
        Vector3 scale = monster.lossyScale;
        body.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        CapsuleCollider capsule = body.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.radius = radius;
        capsule.height = Mathf.Max(height, radius * 2f);
        capsule.center = Vector3.up * (capsule.height * 0.5f);
        Rigidbody rb = body.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        MonsterHurtbox box = body.AddComponent<MonsterHurtbox>();
        box._radius = radius;
        box._height = capsule.height;
        box._hurtByObjects = hurtByObjects;
        box._objectStunMass = objectStunMass;
        box._objectStunTime = objectStunTime;
        box._onHit = onHit;
        return box;
    }

    /// <summary>Reports everything that touches the body now. Called by the controller, so its error handling covers this too.</summary>
    public void Check()
    {
        Vector3 bottom = transform.position + (Vector3.up * _radius);
        Vector3 top = transform.position + (Vector3.up * (_height - _radius));
        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, _radius, _touching, ~0, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            Collider other = _touching[i];
            if (other.TryGetComponent(out HurtCollider hurt))
            {
                CheckHurtCollider(hurt);
            }
            else if (_hurtByObjects && !other.isTrigger && other.attachedRigidbody != null)
            {
                CheckObject(other.attachedRigidbody);
            }
        }
    }

    private void CheckHurtCollider(HurtCollider hurt)
    {
        // Hits of the game's own monsters are ignored, and so are our own explosions.
        bool harmless = !hurt.enemyKill && hurt.enemyDamage <= 0 && !hurt.enemyStun;
        if (!hurt.isActiveAndEnabled || !hurt.enemyLogic || harmless || hurt.enemyDamageCooldown <= 0f
            || hurt.enemyHost != null || GameExplosion.IsOwn(hurt))
        {
            return;
        }

        int damage = hurt.enemyKill ? int.MaxValue : hurt.enemyDamage;
        float stun = hurt.enemyStun && hurt.enemyStunType >= EnemyType.Medium ? hurt.enemyStunTime : 0f;
        _onHit(new MonsterHit(hurt.GetInstanceID(), damage, stun, hurt.enemyDamageCooldown, hurt.transform.root.name));
    }

    private void CheckObject(Rigidbody body)
    {
        PhysGrabObject thing = body.GetComponent<PhysGrabObject>();
        if (thing == null || body.isKinematic || body.GetComponent<EnemyRigidbody>() != null || body.GetComponent<PlayerTumble>() != null
            || body.GetComponent<PhysGrabHinge>() != null || body.GetComponent<PhysGrabCart>() != null)
        {
            return;
        }

        // Only the speed towards the body counts: something it pushes away itself, or that rolls past, does not hurt.
        Vector3 towards = transform.position + (Vector3.up * (_height * 0.5f)) - body.worldCenterOfMass;
        float speed = Vector3.Dot(body.GetPointVelocity(body.worldCenterOfMass), towards.normalized);
        int damage = ObjectImpact.Damage(speed, body.mass);
        if (damage <= 0)
        {
            return;
        }

        float stun = ObjectImpact.Stuns(speed, body.mass, _objectStunMass) ? _objectStunTime : 0f;
        _onHit(new MonsterHit(body.GetInstanceID(), damage, stun, ObjectImmunity, $"{thing.name} at {speed:F1} m/s"));
    }
}
