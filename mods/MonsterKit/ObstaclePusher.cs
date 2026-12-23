using System.Collections.Generic;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// The monster has no physical body, so on its own it would glide through doors and furniture. This shoves what is in front of
/// it: doors swing open, loose objects are pushed aside. Host only, because the host owns the physics objects.
/// </summary>
internal sealed class ObstaclePusher
{
    private const float Interval = 0.15f;
    private const float Radius = 0.7f;
    private const float DoorImpulsePerKilo = 1.5f;
    private const float MaximumPushSpeed = 2.5f;

    private readonly Collider[] _ahead = new Collider[32];
    private readonly HashSet<Rigidbody> _pushed = new HashSet<Rigidbody>();
    private readonly int _mask = SemiFunc.LayerMaskGetPhysGrabObject();
    private float _timer;

    public void Tick(float deltaTime, Vector3 feet, Vector3 direction, float speed)
    {
        _timer -= deltaTime;
        if (_timer > 0f || direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        _timer = Interval;
        _pushed.Clear();
        Vector3 chest = feet + Vector3.up + (direction * 0.6f);
        int count = Physics.OverlapSphereNonAlloc(chest, Radius, _ahead, _mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Rigidbody body = _ahead[i].attachedRigidbody;
            if (body != null && !body.isKinematic && _pushed.Add(body))
            {
                Push(body, chest, direction, speed);
            }
        }
    }

    private static void Push(Rigidbody body, Vector3 chest, Vector3 direction, float speed)
    {
        // Players that lie on the floor and the game's own monsters are physics objects too.
        if (body.GetComponent<EnemyRigidbody>() != null || body.GetComponent<PlayerTumble>() != null || body.GetComponent<PhysGrabObject>() == null)
        {
            return;
        }

        if (body.GetComponent<PhysGrabHinge>() != null)
        {
            body.AddForceAtPosition(direction * (body.mass * DoorImpulsePerKilo), chest, ForceMode.Impulse);
            return;
        }

        float target = Mathf.Min(speed, MaximumPushSpeed);
        float missing = target - Vector3.Dot(body.GetPointVelocity(body.worldCenterOfMass), direction);
        if (missing > 0f)
        {
            // Away from the monster's path, not only forward, so that things end up beside it.
            Vector3 aside = Vector3.ProjectOnPlane(body.worldCenterOfMass - chest, Vector3.up);
            Vector3 way = ((direction * 1.5f) + aside).normalized;
            body.AddForce(way * (missing * 0.5f), ForceMode.VelocityChange);
        }
    }
}
