using System;
using System.Collections.Generic;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Structures;

public enum StructureShape
{
    /// <summary>A block with worn (cut) edges.</summary>
    Block,

    /// <summary>A round bar or drum along Y; slightly bulged when it is short and thick.</summary>
    Rod,

    /// <summary>A lamp glass, standing on Y.</summary>
    Bulb,

    /// <summary>A coil spring along Y.</summary>
    Coil,

    /// <summary>A flat ring (the handle of a key), its axis along X.</summary>
    Ring,
}

/// <summary>One solid piece of a part; everything is relative to the part.</summary>
public readonly struct StructureSolid
{
    public StructureSolid(StructureShape shape, Point3 centre, Point3 size, StructurePaint paint, Point3 turn = default)
    {
        Shape = shape;
        Centre = centre;
        Size = size;
        Paint = paint;
        Turn = turn;
    }

    public StructureShape Shape { get; }

    public Point3 Centre { get; }

    public Point3 Size { get; }

    public StructurePaint Paint { get; }

    /// <summary>Angles in degrees, as in Unity.</summary>
    public Point3 Turn { get; }
}

/// <summary>
/// Turns solids into triangles, without needing Unity: hard edges between all faces, wound clockwise as seen from outside, and
/// texture coordinates in the same density everywhere, with the first one running along the longer side (the grain of wood).
/// </summary>
public sealed class StructureMesh
{
    /// <summary>How often the 64 pixel textures repeat per metre: the same pixel size as on the decoy.</summary>
    public const float Tile = 1.7f;

    private const int Sides = 10;

    private readonly List<Point3> _vertices = new();
    private readonly List<(float U, float V)> _uvs = new();
    private readonly List<int> _triangles = new();
    private StructureSolid _solid;
    private float _shiftU;
    private float _shiftV;

    public IReadOnlyList<Point3> Vertices => _vertices;

    public IReadOnlyList<(float U, float V)> Uvs => _uvs;

    public IReadOnlyList<int> Triangles => _triangles;

    public StructureMesh Add(StructureSolid solid, float shift = 0f)
    {
        _solid = solid;

        // Every solid shows another piece of the texture.
        _shiftU = Fraction((solid.Centre.X * 3.7f) + (solid.Centre.Z * 5.3f) + (shift * 7.1f));
        _shiftV = Fraction((solid.Centre.Y * 4.1f) + (solid.Centre.Z * 2.9f) + (shift * 11.3f));
        switch (solid.Shape)
        {
            case StructureShape.Rod:
                AddRod();
                break;
            case StructureShape.Bulb:
                AddLathe((0.55f, -0.5f), (0.95f, -0.3f), (1f, 0f), (0.8f, 0.3f), (0.35f, 0.48f), (0f, 0.5f));
                break;
            case StructureShape.Coil:
                AddCoil();
                break;
            case StructureShape.Ring:
                AddRing();
                break;
            default:
                AddBlock();
                break;
        }

        return this;
    }

    /// <summary>Turns a point like Unity's Euler angles do: first about Z, then X, then Y.</summary>
    public static Point3 Rotate(Point3 p, Point3 degrees)
    {
        (float x, float y) = Spin(p.X, p.Y, degrees.Z);
        (y, float z) = Spin(y, p.Z, degrees.X);
        (z, x) = Spin(z, x, degrees.Y);
        return new Point3(x, y, z);
    }

    private static (float A, float B) Spin(float a, float b, float degrees)
    {
        double angle = degrees * Math.PI / 180.0;
        float cos = (float)Math.Cos(angle);
        float sin = (float)Math.Sin(angle);
        return ((a * cos) - (b * sin), (a * sin) + (b * cos));
    }

    private void AddBlock()
    {
        float[] half = { _solid.Size.X / 2f, _solid.Size.Y / 2f, _solid.Size.Z / 2f };
        float cut = Math.Min(0.011f, Math.Min(half[0], Math.Min(half[1], half[2])) * 0.45f);
        for (int axis = 0; axis < 3; axis++)
        {
            int a = (axis + 1) % 3;
            int b = (axis + 2) % 3;
            int along = half[a] >= half[b] ? a : b;
            foreach (int side in new[] { -1, 1 })
            {
                Face(along, default, Corner(axis, side, a, -1, b, -1), Corner(axis, side, a, -1, b, 1), Corner(axis, side, a, 1, b, 1), Corner(axis, side, a, 1, b, -1));

                // The cut edge between this face and the next one, running along b.
                foreach (int other in new[] { -1, 1 })
                {
                    Face(b, default, Corner(axis, side, a, other, b, -1), Corner(axis, side, a, other, b, 1), Corner(a, other, axis, side, b, 1), Corner(a, other, axis, side, b, -1));
                }
            }
        }

        foreach (int x in new[] { -1, 1 })
        {
            foreach (int y in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Face(0, default, Corner(0, x, 1, y, 2, z), Corner(1, y, 0, x, 2, z), Corner(2, z, 0, x, 1, y));
                }
            }
        }

        // A corner of the face on axis "full": only that axis reaches the full size.
        Point3 Corner(int full, int fullSide, int second, int secondSide, int third, int thirdSide)
        {
            var p = new float[3];
            p[full] = half[full] * fullSide;
            p[second] = (half[second] - cut) * secondSide;
            p[third] = (half[third] - cut) * thirdSide;
            return new Point3(p[0], p[1], p[2]);
        }
    }

    private void AddRod()
    {
        float thick = Math.Max(_solid.Size.X, _solid.Size.Z);
        float edge = Math.Min(0.25f, thick * 0.12f / Math.Max(0.001f, _solid.Size.Y));
        float belly = _solid.Size.Y < thick * 1.5f ? 1f : 0.96f;
        AddLathe((0f, -0.5f), (0.84f, -0.5f), (0.96f, -0.5f + edge), (belly, 0f), (0.96f, 0.5f - edge), (0.84f, 0.5f), (0f, 0.5f));
    }

    /// <summary>A body of revolution from (radius, height) pairs, bottom to top, 1 being the size of the solid.</summary>
    private void AddLathe(params (float Radius, float Height)[] profile)
    {
        for (int ring = 0; ring + 1 < profile.Length; ring++)
        {
            for (int side = 0; side < Sides; side++)
            {
                Point3 a = On(side, profile[ring]);
                Point3 b = On(side, profile[ring + 1]);
                Point3 c = On(side + 1, profile[ring + 1]);
                Point3 d = On(side + 1, profile[ring]);
                if (profile[ring].Radius <= 0f)
                {
                    Face(1, default, a, b, c);
                }
                else if (profile[ring + 1].Radius <= 0f)
                {
                    Face(1, default, a, b, d);
                }
                else
                {
                    Face(1, default, a, b, c, d);
                }
            }
        }

        Point3 On(int side, (float Radius, float Height) p)
        {
            double angle = side * 2 * Math.PI / Sides;
            return new Point3((float)Math.Sin(angle) * p.Radius * _solid.Size.X / 2f, p.Height * _solid.Size.Y, (float)Math.Cos(angle) * p.Radius * _solid.Size.Z / 2f);
        }
    }

    private void AddCoil()
    {
        const int Turns = 9;
        const int Steps = 12;
        const float Wire = 0.032f;
        float radius = (_solid.Size.X / 2f) - Wire;
        Sweep(Turns * Steps, false, Wire, 6, t =>
        {
            double angle = t * Turns * 2 * Math.PI;
            return new Point3((float)Math.Sin(angle) * radius, (t - 0.5f) * (_solid.Size.Y - (2f * Wire)), (float)Math.Cos(angle) * radius);
        });
    }

    private void AddRing()
    {
        float wire = _solid.Size.X / 2f;
        Sweep(12, true, wire, 5, t =>
        {
            double angle = t * 2 * Math.PI;
            return new Point3(0f, (float)Math.Sin(angle) * ((_solid.Size.Y / 2f) - wire), (float)Math.Cos(angle) * ((_solid.Size.Z / 2f) - wire));
        });
    }

    /// <summary>A wire along a curve.</summary>
    private void Sweep(int steps, bool closed, float wire, int corners, Func<float, Point3> curve)
    {
        var rings = new Point3[steps + 1][];
        var middles = new Point3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            const float Bit = 0.0005f;
            Point3 middle = curve(t);
            Point3 along = Normal(curve(t + Bit) - curve(t - Bit));

            // Outwards from the axis of the curve, which none of our curves runs through.
            Point3 outward = closed ? Normal(middle) : Normal(new Point3(middle.X, 0f, middle.Z));
            Point3 up = Cross(along, outward);
            middles[i] = middle;
            rings[i] = new Point3[corners];
            for (int c = 0; c < corners; c++)
            {
                double angle = c * 2 * Math.PI / corners;
                rings[i][c] = middle + (outward * ((float)Math.Cos(angle) * wire)) + (up * ((float)Math.Sin(angle) * wire));
            }
        }

        for (int i = 0; i < steps; i++)
        {
            Point3 inside = (middles[i] + middles[i + 1]) * 0.5f;
            for (int c = 0; c < corners; c++)
            {
                int next = (c + 1) % corners;
                Face(0, inside, rings[i][c], rings[i + 1][c], rings[i + 1][next], rings[i][next]);
            }
        }
    }

    /// <param name="grain">Axis (0 to 2) the texture runs along.</param>
    /// <param name="inside">A point behind the face.</param>
    /// <param name="corners">Three or four, in order around the face.</param>
    private void Face(int grain, Point3 inside, params Point3[] corners)
    {
        Point3 normal = Cross(corners[1] - corners[0], corners[2] - corners[0]);
        Point3 middle = default;
        foreach (Point3 corner in corners)
        {
            middle += corner * (1f / corners.Length);
        }

        if (Dot(normal, middle - inside) < 0f)
        {
            Array.Reverse(corners);
            normal *= -1f;
        }

        // Of the two other axes, the one the face does not look along.
        int first = (grain + 1) % 3;
        int second = (grain + 2) % 3;
        int across = Math.Abs(Part(normal, first)) <= Math.Abs(Part(normal, second)) ? first : second;
        int start = _vertices.Count;
        foreach (Point3 corner in corners)
        {
            _vertices.Add(Rotate(corner, _solid.Turn) + _solid.Centre);
            _uvs.Add(((Part(corner, grain) * Tile) + _shiftU, (Part(corner, across) * Tile) + _shiftV));
        }

        for (int i = 2; i < corners.Length; i++)
        {
            _triangles.Add(start);
            _triangles.Add(start + i - 1);
            _triangles.Add(start + i);
        }
    }

    private static float Part(Point3 p, int axis) => axis == 0 ? p.X : axis == 1 ? p.Y : p.Z;

    private static float Dot(Point3 a, Point3 b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static Point3 Cross(Point3 a, Point3 b) =>
        new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static Point3 Normal(Point3 p) => p * (1f / Math.Max(1e-9f, p.Length));

    private static float Fraction(float value) => value - (float)Math.Floor(value);
}
