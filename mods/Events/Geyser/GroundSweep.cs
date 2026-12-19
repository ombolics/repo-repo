using UnityEngine;

namespace Events.Geyser;

/// <summary>
/// The geyser's rule: loot that reaches the ground is gone. It is saved only by being held, being in a cart, or being
/// stopped by something that is not the ground (a player, a cart, another thrown item).
/// </summary>
internal static class GroundSweep
{
    private const float ProbeDistance = 0.4f;
    private static readonly RaycastHit[] Hits = new RaycastHit[8];

    public static bool ShouldDestroy(EventLoot item)
    {
        if (!item.IsFalling || item.IsHeld)
        {
            return false;
        }

        Vector3 position = item.transform.position;
        if (CartTally.IsInAnyCart(position))
        {
            return false;
        }

        int count = Physics.RaycastNonAlloc(position, Vector3.down, Hits, ProbeDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        RaycastHit? ground = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Hits[i];
            if (hit.collider.transform.IsChildOf(item.transform) || hit.distance >= nearest)
            {
                continue;
            }

            nearest = hit.distance;
            ground = hit;
        }

        if (ground is not { } surface)
        {
            return false;
        }

        // Landing on a cart, a player or another thrown item is not landing on the ground.
        Collider other = surface.collider;
        return other.GetComponentInParent<PhysGrabCart>() == null
            && other.GetComponentInParent<PlayerAvatar>() == null
            && other.GetComponentInParent<EventLoot>() == null;
    }

    /// <summary>
    /// Destroys the item the way the game destroys a broken valuable: with its break sound and particles, on every client
    /// (host only). Forced, because some valuables are flagged as undestroyable.
    /// </summary>
    public static void Destroy(EventLoot item)
    {
        item.Doomed = true;
        if (GameFields.TryDestroyWithEffects(item.gameObject))
        {
            return;
        }

        if (item.Grab != null)
        {
            item.Grab.DestroyPhysGrabObject();
        }
        else
        {
            Object.Destroy(item.gameObject);
        }
    }
}
