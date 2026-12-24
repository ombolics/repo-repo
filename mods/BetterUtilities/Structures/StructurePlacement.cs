using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>Finds out where a structure would stand for the local player, and why it cannot.</summary>
internal static class StructurePlacement
{
    // The near end of a bridge lies this far in front of the player's feet.
    private const float NearDistance = 0.35f;

    private const float SteepestGround = 0.75f;

    internal readonly struct Result
    {
        public Result(StructurePose pose, string? problem)
        {
            Pose = pose;
            Problem = problem;
        }

        /// <summary>Where it would stand; also given when it does not fit, for the preview.</summary>
        public StructurePose Pose { get; }

        /// <summary>Null when it fits.</summary>
        public string? Problem { get; }
    }

    public static Result Find(StructureKind kind, Vector3 feet, float yaw) =>
        kind == StructureKind.Bridge ? FindBridge(feet, yaw) : FindTower(feet, yaw);

    private static Result FindTower(Vector3 feet, float yaw)
    {
        float height = StructurePose.TowerHeight;
        if (!Ground(feet, 0.6f, 1.2f, out Vector3 ground))
        {
            return new Result(Tower(feet), "Stand on solid ground");
        }

        // How much room is there above the whole platform?
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        const float Start = 0.5f;
        float half = (StructurePose.TowerWidth / 2f) - 0.05f;
        var slab = new Vector3(half, 0.05f, half);
        if (Physics.CheckBox(ground + (Vector3.up * Start), new Vector3(half, 0.15f, half), turn, Level, QueryTriggerInteraction.Ignore))
        {
            return new Result(Tower(ground), "Not enough room");
        }

        float ceiling = Physics.BoxCast(ground + (Vector3.up * Start), slab, Vector3.up, out RaycastHit hit, turn,
            StructurePose.TowerHeight + StructurePose.HeadRoom, Level, QueryTriggerInteraction.Ignore)
            ? Start + hit.distance
            : float.MaxValue;
        height = StructurePose.TowerHeightUnder(ceiling);
        if (height <= 0f)
        {
            height = StructurePose.MinTowerHeight;
            return new Result(Tower(ground), "The ceiling is too low");
        }

        return new Result(Tower(ground), Forbidden(ground));

        StructurePose Tower(Vector3 position) => new(StructureKind.Tower, position.ToPoint(), yaw, 0f, height);
    }

    private static Result FindBridge(Vector3 feet, float yaw)
    {
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 near = feet + (forward * NearDistance);
        float slope = 0f;
        if (!Ground(near, 0.6f, 1.2f, out Vector3 start))
        {
            return new Result(Bridge(near), "Stand on solid ground");
        }

        // A sloping bridge reaches less far, so the far end is looked up again with the slope found.
        Vector3 end = default;
        for (int i = 0; i < 3; i++)
        {
            Vector3 far = start + (forward * (StructurePose.BridgeLength * Mathf.Cos(slope * Mathf.Deg2Rad) - 0.1f));
            if (!Ground(far, 1.95f, 3.9f, out end))
            {
                return new Result(Bridge(start), "Nothing to rest on at the other end");
            }

            float? found = StructurePose.SlopeFor(end.y - start.y);
            if (found == null)
            {
                return new Result(Bridge(start), "Too steep");
            }

            slope = found.Value;
        }

        StructurePose pose = Bridge(start);
        Quaternion lie = StructureBody.RotationOf(pose);
        Vector3 middle = start + (lie * new Vector3(0f, 0f, StructurePose.BridgeLength / 2f));
        float halfLength = StructurePose.BridgeLength / 2f;

        // Room to walk above the deck, and nothing loose where the deck will be.
        bool blocked = Physics.CheckBox(middle + (lie * new Vector3(0f, 0.95f, 0f)),
                new Vector3((StructurePose.BridgeWidth / 2f) - 0.1f, 0.6f, halfLength - 0.25f), lie, Level, QueryTriggerInteraction.Ignore)
            || Physics.CheckBox(middle, new Vector3(StructurePose.BridgeWidth / 2f, 0.1f, halfLength), lie,
                LayerMask.GetMask("PhysGrabObject", "PhysGrabObjectHinge"), QueryTriggerInteraction.Ignore);
        return new Result(pose, blocked ? "Something is in the way" : Forbidden(start) ?? Forbidden(end));

        StructurePose Bridge(Vector3 position) => new(StructureKind.Bridge, position.ToPoint(), yaw, slope, 0f);
    }

    private static int Level => LayerMask.GetMask("Default");

    private static bool Ground(Vector3 position, float above, float reach, out Vector3 point)
    {
        bool found = Physics.Raycast(position + (Vector3.up * above), Vector3.down, out RaycastHit hit, reach, Level, QueryTriggerInteraction.Ignore);
        point = hit.point;
        return found && hit.normal.y >= SteepestGround;
    }

    /// <summary>The truck and the extraction points stay free.</summary>
    private static string? Forbidden(Vector3 position)
    {
        foreach (Collider collider in Physics.OverlapSphere(
            position + (Vector3.up * 0.5f), 0.3f, LayerMask.GetMask("RoomVolume"), QueryTriggerInteraction.Collide))
        {
            var room = collider.GetComponentInParent<RoomVolume>();
            if (room && (room.Truck || room.Extraction))
            {
                return room.Truck ? "Not in the truck" : "Not at an extraction point";
            }
        }

        return null;
    }
}
