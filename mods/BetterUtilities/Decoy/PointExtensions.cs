using BetterUtilities.Core.Decoy;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>Conversions between Unity vectors and the plain points of Core.</summary>
internal static class PointExtensions
{
    public static Point3 ToPoint(this Vector3 vector) => new(vector.x, vector.y, vector.z);

    public static Vector3 ToVector(this Point3 point) => new(point.X, point.Y, point.Z);
}
