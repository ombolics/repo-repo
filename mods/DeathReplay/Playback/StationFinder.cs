using UnityEngine;

namespace DeathReplay.Playback;

/// <summary>
/// Finds room for the station in the shop: on the left when you step out of the truck. The shop's rooms are chosen and turned
/// at random behind a truck door that is always the same, so the place is measured from the door and checked with physics.
/// Checked against the room layouts of game v0.5.4 (docs/game/items-and-shop.md).
/// </summary>
internal static class StationFinder
{
    /// <summary>Room the station needs: half its width, height and depth.</summary>
    private static readonly Vector3 _halfSize = new(1.05f, 1.42f, 0.4f);

    private static int Solid => LayerMask.GetMask(
        "Default", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");

    /// <summary>The floor in front of the player, with the screen towards them.</summary>
    public static Pose InFrontOf(Transform view)
    {
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        if (forward == Vector3.zero)
        {
            forward = Vector3.forward;
        }

        int walls = LayerMask.GetMask("Default");
        float distance = Physics.Raycast(view.position, forward, out RaycastHit wall, 4f, walls, QueryTriggerInteraction.Ignore)
            ? Mathf.Max(1.2f, wall.distance - _halfSize.z - 0.1f)
            : 3.2f;
        Vector3 place = view.position + (forward * distance);
        if (Physics.Raycast(place, Vector3.down, out RaycastHit floor, 6f, walls, QueryTriggerInteraction.Ignore))
        {
            place = floor.point;
        }

        return new Pose(place, Quaternion.LookRotation(forward));
    }

    public static bool TryFindInShop(out Pose best)
    {
        best = default;
        TruckDoor door = Object.FindObjectOfType<TruckDoor>();
        StartRoom? room = door ? door.GetComponentInParent<StartRoom>() : null;
        if (!room)
        {
            return false;
        }

        Vector3 outside = room!.transform.forward;
        Vector3 left = -room.transform.right;
        Vector3 origin = door!.transform.position;
        origin.y = room.transform.position.y;
        Vector3 viewer = origin + (outside * 1.5f);

        float bestScore = float.MaxValue;
        for (float aside = 2.9f; aside <= 6.9f; aside += 0.2f)
        {
            for (float away = 0.6f; away <= 8f; away += 0.2f)
            {
                Vector3 place = origin + (left * aside) + (outside * away);
                if (!Physics.Raycast(place + Vector3.up, Vector3.down, out RaycastHit floor, 1.2f, Solid, QueryTriggerInteraction.Ignore)
                    || floor.rigidbody || Mathf.Abs(floor.point.y - origin.y) > 0.1f)
                {
                    continue;
                }

                for (int turn = 0; turn < 8; turn++)
                {
                    Quaternion rotation = room.transform.rotation * Quaternion.Euler(0f, turn * 45f, 0f);
                    if (IsFree(floor.point, rotation))
                    {
                        float score = Score(floor.point, rotation, viewer, origin + (left * 3.5f) + (outside * 3f), turn);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            best = new Pose(floor.point, rotation);
                        }
                    }
                }
            }
        }

        return bestScore < float.MaxValue;
    }

    // Forward points away from the viewer, into the back of the station.
    private static bool IsFree(Vector3 floor, Quaternion rotation)
    {
        Vector3 back = rotation * Vector3.forward;
        Vector3 centre = floor + (Vector3.up * (_halfSize.y + 0.1f));
        if (Physics.CheckBox(centre, _halfSize, rotation, Solid, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // Somebody has to be able to stand in front of it.
        Vector3 standing = floor + (Vector3.up * 1.1f) - (back * (_halfSize.z + 0.8f));
        return !Physics.CheckBox(standing, new Vector3(0.85f, 0.8f, 0.8f), rotation, Solid, QueryTriggerInteraction.Ignore);
    }

    private static float Score(Vector3 floor, Quaternion rotation, Vector3 viewer, Vector3 ideal, int turn)
    {
        Vector3 back = rotation * Vector3.forward;
        Vector3 toViewer = Vector3.ProjectOnPlane(viewer - floor, Vector3.up).normalized;
        float score = 0.5f * Vector3.Distance(floor, ideal);
        score += 2.5f * (1f - Vector3.Dot(-back, toViewer));
        if (!Physics.Raycast(floor + (Vector3.up * 1.4f), back, _halfSize.z + 0.5f, Solid, QueryTriggerInteraction.Ignore))
        {
            score += 1.5f; // rather against a wall or a shelf than in the middle of the room
        }

        if (Physics.Linecast(viewer + (Vector3.up * 1.5f), floor + (Vector3.up * 2f), Solid, QueryTriggerInteraction.Ignore))
        {
            score += 3f; // not visible from the truck
        }

        return score + (turn % 2 == 1 ? 0.7f : 0f); // the shop's furniture stands square
    }
}
