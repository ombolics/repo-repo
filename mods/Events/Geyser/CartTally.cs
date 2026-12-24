using System.Collections.Generic;
using UnityEngine;

namespace Events.Geyser;

/// <summary>Sums the current value of the event's own valuables that lie inside any cart's catch volume.</summary>
internal static class CartTally
{
    private static PhysGrabCart[] _carts = System.Array.Empty<PhysGrabCart>();

    /// <summary>Looks the carts up again (they are few, but searching every frame would be wasteful).</summary>
    public static void RefreshCarts() => _carts = Object.FindObjectsByType<PhysGrabCart>(FindObjectsSortMode.None);

    public static bool IsInAnyCart(Vector3 position)
    {
        foreach (PhysGrabCart cart in _carts)
        {
            if (cart != null && Contains(cart, position))
            {
                return true;
            }
        }

        return false;
    }

    public static int Count(IReadOnlyList<EventLoot> loot)
    {
        RefreshCarts();
        PhysGrabCart[] carts = _carts;
        if (carts.Length == 0)
        {
            return 0;
        }

        int total = 0;
        foreach (EventLoot item in loot)
        {
            // A valuable that broke apart or was destroyed is gone: it no longer counts.
            if (item == null || item.Valuable == null)
            {
                continue;
            }

            Vector3 position = item.transform.position;
            foreach (PhysGrabCart cart in carts)
            {
                if (Contains(cart, position))
                {
                    total += GameFields.CurrentValue(item.Valuable);
                    break;
                }
            }
        }

        return total;
    }

    // ClosestPoint is exact for the cart's (convex) catch box even when the cart is tilted; AABB bounds would not be.
    private static bool Contains(PhysGrabCart cart, Vector3 position)
    {
        Collider? volume = GameFields.CatchVolume(cart);
        return volume != null && (volume.ClosestPoint(position) - position).sqrMagnitude < 0.0001f;
    }
}
