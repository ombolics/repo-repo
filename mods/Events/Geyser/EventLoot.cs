using UnityEngine;

namespace Events.Geyser;

/// <summary>
/// One item the geyser threw. Only these count towards the catch (a plain cart diff could be gamed). It also carries the
/// launch (a fresh valuable is kinematic for a moment, and Unity ignores velocity then) and a weaker gravity, so the items
/// drift down slowly enough to be caught.
/// </summary>
internal sealed class EventLoot : MonoBehaviour
{
    private const float MaxWaitSeconds = 3f;

    private Rigidbody? _body;
    private float _waited;

    public ValuableObject Valuable { get; set; } = null!;

    public PhysGrabObject? Grab { get; set; }

    /// <summary>Velocity still to apply once the game hands the rigidbody over to physics.</summary>
    public Vector3? PendingVelocity { get; set; }

    /// <summary>1 is normal gravity; below 1 the item falls slower while it is free (not held).</summary>
    public float GravityScale { get; set; } = 1f;

    public bool Launched { get; private set; }

    /// <summary>Seconds since the throw.</summary>
    public float AirTime { get; private set; }

    public bool IsHeld => Grab != null && Grab.grabbed;

    public Rigidbody? Body => _body != null ? _body : _body = GetComponentInChildren<Rigidbody>();

    /// <summary>True once the item has been thrown, has stopped rising, and has been in the air long enough to be sure.</summary>
    public bool IsFalling => Launched && !Doomed && AirTime > 0.5f && Body != null && VerticalSpeed(Body) < 0.5f;

    /// <summary>Set once the sweep ordered its destruction, so it is not ordered again while the removal is on its way.</summary>
    public bool Doomed { get; set; }

#pragma warning disable CS0618 // 'velocity' is obsolete in newer Unity, but the CI reference package (older Unity) lacks 'linearVelocity'.
    private static float VerticalSpeed(Rigidbody body) => body.velocity.y;
#pragma warning restore CS0618

    public void Tick(float deltaTime)
    {
        if (Launched)
        {
            AirTime += deltaTime;
            return;
        }

        if (PendingVelocity is not { } velocity || Body == null)
        {
            return;
        }

        _waited += deltaTime;
        if (Body.isKinematic && _waited < MaxWaitSeconds)
        {
            return;
        }

        // Still kinematic after the wait: release it ourselves rather than lose the throw.
        Body.isKinematic = false;
#pragma warning disable CS0618 // 'velocity' is obsolete in newer Unity, but the CI reference package (older Unity) lacks 'linearVelocity'.
        Body.velocity = velocity;
#pragma warning restore CS0618
        PendingVelocity = null;
        Launched = true;
    }

    private void FixedUpdate()
    {
        if (!Launched || GravityScale >= 1f || IsHeld || Body == null || Body.isKinematic)
        {
            return;
        }

        // Counter part of gravity instead of switching it off, so the game's own physics rules keep applying.
        Body.AddForce(Physics.gravity * (GravityScale - 1f), ForceMode.Acceleration);
    }
}
