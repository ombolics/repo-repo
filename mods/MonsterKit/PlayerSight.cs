using System.Collections.Generic;
using UnityEngine;

namespace MonsterKit;

/// <summary>Who is in the level, and whether something solid is between two points.</summary>
internal static class PlayerSight
{
    private static readonly RaycastHit[] Hits = new RaycastHit[32];

    /// <summary>Players that are alive and in play. Fills <paramref name="result"/>.</summary>
    public static void Living(List<PlayerAvatar> result)
    {
        result.Clear();
        if (GameDirector.instance == null)
        {
            return;
        }

        foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
        {
            if (player != null && !GameFields.IsPlayerDead(player) && !GameFields.IsPlayerDisabled(player))
            {
                result.Add(player);
            }
        }
    }

    /// <summary>The point the game's monsters look at when they look for this player (it moves down when they crouch).</summary>
    public static Vector3 EyesOf(PlayerAvatar player)
    {
        Transform? vision = player.PlayerVisionTarget != null ? player.PlayerVisionTarget.VisionTransform : null;
        return vision != null ? vision.position : player.transform.position + (Vector3.up * 1.2f);
    }

    /// <summary>
    /// Nothing but players, monsters and carried objects is on the line. The sight mask contains the players' own bodies, so a plain "did the ray
    /// hit anything" would always say blocked: the target's body is in front of the target point.
    /// </summary>
    public static bool IsClear(Vector3 from, Vector3 to, int mask)
    {
        Vector3 line = to - from;
        float distance = line.magnitude;
        if (distance < 0.01f)
        {
            return true;
        }

        int count = Physics.RaycastNonAlloc(from, line / distance, Hits, distance, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            bool living = hit.CompareTag("Player")
                || hit.CompareTag("Enemy")
                || hit.GetComponentInParent<PlayerTumble>() != null
                || hit.GetComponentInParent<EnemyRigidbody>() != null;
            if (!living && !IsCarried(hit))
            {
                return false;
            }
        }

        return true;
    }

    // Holding a valuable in front of you is no hiding place (the game's monsters spot carried objects too).
    private static bool IsCarried(Collider hit)
    {
        PhysGrabObject thing = hit.GetComponentInParent<PhysGrabObject>();
        return thing != null && thing.playerGrabbing.Count > 0;
    }
}
