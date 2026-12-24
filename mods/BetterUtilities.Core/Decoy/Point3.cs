using System;

namespace BetterUtilities.Core.Decoy;

/// <summary>A point or direction in the level, in metres, without needing Unity's vector type.</summary>
public readonly struct Point3
{
    public Point3(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public float X { get; }

    public float Y { get; }

    public float Z { get; }

    public float Length => (float)Math.Sqrt((X * X) + (Y * Y) + (Z * Z));

    public bool IsFinite => Finite(X) && Finite(Y) && Finite(Z);

    public static Point3 operator +(Point3 a, Point3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Point3 operator -(Point3 a, Point3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Point3 operator *(Point3 a, float factor) => new(a.X * factor, a.Y * factor, a.Z * factor);

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
