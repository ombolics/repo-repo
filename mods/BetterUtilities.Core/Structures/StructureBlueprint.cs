using System;
using System.Collections.Generic;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Structures;

public enum StructurePaint
{
    Wood,
    PaleWood,
    DarkWood,
    Tin,
    Cream,
    Steel,
    Rubber,
    Rope,
    Lamp,
}

/// <summary>A piece that pops up, shakes and breaks off as a whole.</summary>
public sealed class StructurePart
{
    private readonly List<StructureSolid> _solids = new();

    public StructurePart(string name, Point3 centre, float order = 0f, Point3 turn = default)
    {
        Name = name;
        Centre = centre;
        Order = order;
        Turn = turn;
    }

    public string Name { get; }

    public Point3 Centre { get; }

    /// <summary>When it pops up: 0 first, 1 last.</summary>
    public float Order { get; }

    /// <summary>Angles in degrees, as in Unity.</summary>
    public Point3 Turn { get; }

    public IReadOnlyList<StructureSolid> Solids => _solids;

    public StructurePart With(StructureShape shape, Point3 centre, Point3 size, StructurePaint paint, Point3 turn = default)
    {
        _solids.Add(new StructureSolid(shape, centre, size, paint, turn));
        return this;
    }
}

/// <summary>
/// What the structures are made of: crooked planks on a tin frame with a wind-up key, from the maker of the decoy. X is right, Y
/// up, Z forward; the surface to stand on is at <see cref="DeckTop"/> for the bridge and at 0 for the tower's platform.
/// </summary>
public static class StructureBlueprint
{
    /// <summary>The deck lies this much above the ground at its ends: visible, but no step for wheels.</summary>
    public const float DeckTop = 0.05f;

    public const float PlatformThickness = 0.18f;

    public const int ArmStages = 3;

    /// <summary>Sideways distance of the scissor arms from the middle.</summary>
    public const float ArmSide = 0.66f;

    /// <summary>Lowest point of the arms and of the spring.</summary>
    public const float FootTop = 0.13f;

    // Between the hinges of the scissor arms, front to back.
    private const float ArmSpan = 1.35f;

    private static readonly StructurePaint[] _woods = { StructurePaint.Wood, StructurePaint.PaleWood, StructurePaint.Wood, StructurePaint.DarkWood };

    /// <summary>Where the key sits on the bridge and on the foot of the tower; it turns about X.</summary>
    public static Point3 KeyOf(StructureKind kind) =>
        kind == StructureKind.Bridge ? new Point3(1.02f, 0.13f, 0.75f) : new Point3(0.88f, 0.22f, 0f);

    /// <summary>Starts at the near end and runs along Z.</summary>
    public static IReadOnlyList<StructurePart> Bridge()
    {
        const float Length = StructurePose.BridgeLength;
        const float Width = StructurePose.BridgeWidth;
        const int Planks = 14;
        const int Sections = 3;
        const float Lip = 0.2f;
        var random = new Random(11);
        var parts = new List<StructurePart>();
        float pitch = (Length - (2f * Lip)) / Planks;
        for (int i = 0; i < Planks; i++)
        {
            float z = Lip + ((i + 0.5f) * pitch);
            float width = Width - 0.10f + Jitter(random, 0.07f);
            float top = DeckTop - 0.028f;
            var plank = new StructurePart("Plank", new Point3(Jitter(random, 0.03f), top, z), z / Length,
                new Point3(Jitter(random, 0.8f), Jitter(random, 1.7f), Jitter(random, 0.5f)));
            plank.With(StructureShape.Block, default, new Point3(width, 0.055f, pitch - 0.022f), _woods[random.Next(_woods.Length)]);
            foreach (float side in new[] { -1f, 1f })
            {
                plank.With(StructureShape.Rod, new Point3(side * 0.62f, 0.029f, Jitter(random, 0.05f)), new Point3(0.035f, 0.012f, 0.035f), StructurePaint.Steel);
            }

            parts.Add(plank);
        }

        // Tin lips that lead wheels up from the ground.
        foreach (float end in new[] { 0f, 1f })
        {
            float inward = end < 0.5f ? 1f : -1f;
            var lip = new StructurePart("Lip", new Point3(0f, DeckTop - 0.03f, (end * Length) + (inward * Lip * 0.5f)), end, new Point3(-9f * inward, 0f, 0f));
            lip.With(StructureShape.Block, default, new Point3(Width - 0.06f, 0.03f, Lip + 0.03f), StructurePaint.Tin);
            for (int i = -3; i <= 3; i++)
            {
                lip.With(StructureShape.Block, new Point3(i * 0.24f, 0.016f, 0f), new Point3(0.1f, 0.014f, Lip * 0.7f), StructurePaint.Cream, new Point3(0f, 32f, 0f));
            }

            parts.Add(lip);
        }

        float section = Length / Sections;
        foreach (float side in new[] { -1f, 1f })
        {
            for (int s = 0; s < Sections; s++)
            {
                float z = (s + 0.5f) * section;
                var girder = new StructurePart("Girder", new Point3(side * 0.62f, -0.05f, z), z / Length);
                girder.With(StructureShape.Block, default, new Point3(0.07f, 0.09f, section - 0.01f), StructurePaint.Steel);
                girder.With(StructureShape.Rod, new Point3(0f, -0.21f, 0f), new Point3(0.05f, section * 0.62f, 0.05f), StructurePaint.Steel, new Point3(90f, 0f, 0f));
                foreach (float lean in new[] { -1f, 1f })
                {
                    girder.With(StructureShape.Rod, new Point3(0f, -0.12f, lean * section * 0.38f), new Point3(0.035f, 0.36f, 0.035f), StructurePaint.Tin, new Point3(lean * 62f, 0f, 0f));
                    girder.With(StructureShape.Rod, new Point3(0f, -0.21f, lean * section * 0.3f), new Point3(0.09f, 0.07f, 0.09f), StructurePaint.Rubber, new Point3(0f, 0f, 90f));
                }

                parts.Add(girder);

                // The painted edge, striped like a barrier.
                var edge = new StructurePart("Edge", new Point3(side * 0.88f, 0.065f, z), z / Length);
                edge.With(StructureShape.Block, default, new Point3(0.06f, 0.11f, section - 0.03f), StructurePaint.Tin);
                for (int i = -1; i <= 1; i++)
                {
                    edge.With(StructureShape.Block, new Point3(0f, 0f, i * section * 0.31f), new Point3(0.066f, 0.116f, 0.14f), StructurePaint.Cream);
                }

                parts.Add(edge);
            }

            AddRailing(parts, side, Length);
        }

        AddKeyHousing(parts, KeyOf(StructureKind.Bridge), 0.16f, KeyOf(StructureKind.Bridge).Z / Length);
        return parts;
    }

    /// <summary>The part of the tower that goes up; its top is at 0.</summary>
    public static IReadOnlyList<StructurePart> Platform()
    {
        const float Width = StructurePose.TowerWidth;
        const int Planks = 7;
        var random = new Random(23);
        var parts = new List<StructurePart>();
        float pitch = (Width - 0.08f) / Planks;
        for (int i = 0; i < Planks; i++)
        {
            float x = (i + 0.5f - (Planks / 2f)) * pitch;
            var plank = new StructurePart("Plank", new Point3(x, -0.028f, Jitter(random, 0.02f)), 0f,
                new Point3(Jitter(random, 0.4f), Jitter(random, 1.1f), Jitter(random, 0.9f)));
            plank.With(StructureShape.Block, default, new Point3(pitch - 0.02f, 0.055f, Width - 0.07f + Jitter(random, 0.05f)), _woods[random.Next(_woods.Length)]);
            foreach (float end in new[] { -1f, 1f })
            {
                plank.With(StructureShape.Rod, new Point3(Jitter(random, 0.05f), 0.029f, end * 0.7f), new Point3(0.035f, 0.012f, 0.035f), StructurePaint.Steel);
            }

            parts.Add(plank);
        }

        for (int side = 0; side < 4; side++)
        {
            var turn = new Point3(0f, side * 90f, 0f);
            var rim = new StructurePart("Rim", StructureMesh.Rotate(new Point3(0f, -0.115f, (Width / 2f) - 0.03f), turn), 0f, turn);
            rim.With(StructureShape.Block, default, new Point3(Width - 0.12f, 0.13f, 0.055f), StructurePaint.Tin);
            for (int i = -2; i <= 2; i++)
            {
                rim.With(StructureShape.Block, new Point3(i * 0.31f, 0f, 0f), new Point3(0.15f, 0.136f, 0.063f), StructurePaint.Cream);
            }

            parts.Add(rim);

            // Rounded corners, two of them with a lamp.
            Point3 corner = StructureMesh.Rotate(new Point3((Width / 2f) - 0.045f, -0.11f, (Width / 2f) - 0.045f), turn);
            var post = new StructurePart("Corner", corner);
            post.With(StructureShape.Rod, default, new Point3(0.13f, 0.17f, 0.13f), StructurePaint.Steel);
            if (side % 2 == 0)
            {
                AddLamp(post, new Point3(0f, 0.08f, 0f));
            }

            parts.Add(post);
        }

        var plate = new StructurePart("Spring plate", new Point3(0f, -0.09f, 0f));
        plate.With(StructureShape.Rod, default, new Point3(0.72f, 0.05f, 0.72f), StructurePaint.Steel);
        plate.With(StructureShape.Rod, new Point3(0f, -0.045f, 0f), new Point3(0.5f, 0.05f, 0.5f), StructurePaint.Tin);
        foreach (float side in new[] { -1f, 1f })
        {
            plate.With(StructureShape.Block, new Point3(side * ArmSide, -0.045f, 0f), new Point3(0.12f, 0.07f, 1.5f), StructurePaint.Steel);
        }

        parts.Add(plate);
        return parts;
    }

    /// <summary>The part of the tower that stays on the ground, which is at 0.</summary>
    public static IReadOnlyList<StructurePart> Foot()
    {
        var parts = new List<StructurePart>();
        foreach (float side in new[] { -1f, 1f })
        {
            var rail = new StructurePart("Rail", new Point3(side * ArmSide, 0.09f, 0f));
            rail.With(StructureShape.Block, default, new Point3(0.13f, 0.08f, 1.56f), StructurePaint.Tin);
            foreach (float end in new[] { -1f, 1f })
            {
                rail.With(StructureShape.Block, new Point3(0f, 0f, end * 0.55f), new Point3(0.136f, 0.086f, 0.14f), StructurePaint.Cream);
                rail.With(StructureShape.Rod, new Point3(0f, -0.055f, end * 0.72f), new Point3(0.24f, 0.075f, 0.24f), StructurePaint.Rubber);
            }

            parts.Add(rail);
            var cross = new StructurePart("Cross", new Point3(0f, 0.08f, side * 0.62f));
            cross.With(StructureShape.Rod, default, new Point3(0.07f, 1.3f, 0.07f), StructurePaint.Steel, new Point3(0f, 0f, 90f));
            parts.Add(cross);
        }

        var drum = new StructurePart("Drum", new Point3(0f, 0.065f, 0f));
        drum.With(StructureShape.Rod, default, new Point3(0.8f, 0.11f, 0.8f), StructurePaint.Tin);
        drum.With(StructureShape.Rod, new Point3(0f, 0.05f, 0f), new Point3(0.66f, 0.05f, 0.66f), StructurePaint.Steel);
        drum.With(StructureShape.Block, new Point3(0f, -0.02f, 0f), new Point3(1.3f, 0.05f, 0.16f), StructurePaint.Steel);
        parts.Add(drum);
        AddKeyHousing(parts, KeyOf(StructureKind.Tower), 0.2f, 0f);
        return parts;
    }

    /// <summary>The spring that throws the platform up, at full height; its middle is at 0.</summary>
    public static StructurePart Spring(float height)
    {
        var part = new StructurePart("Spring", default);
        part.With(StructureShape.Coil, default, new Point3(0.46f, SpringLength(height), 0.46f), StructurePaint.Steel);
        return part;
    }

    /// <summary>From the drum to the plate, for a given height of the platform.</summary>
    public static float SpringLength(float height) => Math.Max(0.02f, height - FootTop - 0.15f);

    /// <summary>The wind-up key; it turns about X, which points away from the structure.</summary>
    public static StructurePart Key()
    {
        var part = new StructurePart("Key", default);
        part.With(StructureShape.Rod, new Point3(0.06f, 0f, 0f), new Point3(0.06f, 0.2f, 0.06f), StructurePaint.Steel, new Point3(0f, 0f, 90f));
        part.With(StructureShape.Rod, new Point3(0.16f, 0f, 0f), new Point3(0.1f, 0.055f, 0.1f), StructurePaint.Steel, new Point3(0f, 0f, 90f));
        foreach (float side in new[] { -1f, 1f })
        {
            part.With(StructureShape.Ring, new Point3(0.16f, 0f, side * 0.14f), new Point3(0.05f, 0.2f, 0.22f), StructurePaint.Steel);
        }

        return part;
    }

    /// <summary>One bar of the scissors at full height, along Z.</summary>
    /// <param name="height">Full height of the platform.</param>
    /// <param name="side">-1 left, 1 right.</param>
    /// <param name="lean">Which of the two crossing bars.</param>
    public static StructurePart ArmBar(float height, float side, float lean)
    {
        float length = Arm(height, 0).Length;
        var part = new StructurePart("Arm", new Point3((ArmSide + (lean * 0.028f)) * side, 0f, 0f));
        part.With(StructureShape.Block, default, new Point3(0.035f, 0.085f, length + 0.05f), lean > 0f ? StructurePaint.Tin : StructurePaint.Cream);
        foreach (float end in new[] { -1f, 0f, 1f })
        {
            part.With(StructureShape.Rod, new Point3(0f, 0f, end * length / 2f), new Point3(0.075f, 0.06f, 0.075f), StructurePaint.Rubber, new Point3(0f, 0f, 90f));
        }

        return part;
    }

    /// <summary>How the bars of the scissors lie. They turn and stretch as the platform rises.</summary>
    /// <param name="height">Height of the platform right now.</param>
    /// <param name="stage">0 at the bottom.</param>
    public static (float Middle, float Angle, float Length) Arm(float height, int stage)
    {
        float reach = Math.Max(0.02f, height - PlatformThickness - FootTop) / ArmStages;
        return (FootTop + ((stage + 0.5f) * reach), (float)(Math.Atan2(reach, ArmSpan) * 180.0 / Math.PI),
            (float)Math.Sqrt((reach * reach) + (ArmSpan * ArmSpan)));
    }

    /// <summary>Posts with a sagging rope, lower than a hand: it says "bridge" but holds nobody.</summary>
    private static void AddRailing(List<StructurePart> parts, float side, float length)
    {
        const int Posts = 4;
        const float Height = 0.5f;
        const float X = 0.88f;
        float step = (length - 0.24f) / (Posts - 1);
        for (int i = 0; i < Posts; i++)
        {
            float z = 0.12f + (i * step);
            float lean = ((i * 37) % 5) - 2f;
            var post = new StructurePart("Post", new Point3(side * X, 0.1f, z), z / length, new Point3(lean, 0f, -side * 2f));
            post.With(StructureShape.Rod, new Point3(0f, Height / 2f, 0f), new Point3(0.05f, Height, 0.05f), StructurePaint.Steel);
            post.With(StructureShape.Rod, new Point3(0f, 0.03f, 0f), new Point3(0.09f, 0.06f, 0.09f), StructurePaint.Rubber);
            if ((i == 0 && side < 0f) || (i == Posts - 1 && side > 0f))
            {
                AddLamp(post, new Point3(0f, Height, 0f));
            }
            else
            {
                post.With(StructureShape.Bulb, new Point3(0f, Height + 0.02f, 0f), new Point3(0.075f, 0.075f, 0.075f), StructurePaint.Tin);
            }

            parts.Add(post);
            if (i + 1 < Posts)
            {
                AddRope(parts, side * X, z, step, 0.1f + Height - 0.05f, length);
            }
        }
    }

    private static void AddRope(List<StructurePart> parts, float x, float z, float span, float height, float length)
    {
        const int Pieces = 6;
        var rope = new StructurePart("Rope", new Point3(x, height, z + (span / 2f)), (z + (span / 2f)) / length);
        for (int i = 0; i < Pieces; i++)
        {
            (float z0, float y0) = Hang(i / (float)Pieces);
            (float z1, float y1) = Hang((i + 1) / (float)Pieces);
            float piece = (float)Math.Sqrt(((z1 - z0) * (z1 - z0)) + ((y1 - y0) * (y1 - y0)));
            float angle = (float)(Math.Atan2(z1 - z0, y1 - y0) * 180.0 / Math.PI);
            rope.With(StructureShape.Rod, new Point3(0f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Point3(0.032f, piece + 0.012f, 0.032f), StructurePaint.Rope, new Point3(angle, 0f, 0f));
        }

        parts.Add(rope);

        (float Z, float Y) Hang(float t) => ((t - 0.5f) * span, -0.13f * (1f - (4f * (t - 0.5f) * (t - 0.5f))));
    }

    private static void AddLamp(StructurePart part, Point3 foot)
    {
        part.With(StructureShape.Rod, foot + new Point3(0f, 0.02f, 0f), new Point3(0.1f, 0.05f, 0.1f), StructurePaint.Rubber);
        part.With(StructureShape.Bulb, foot + new Point3(0f, 0.095f, 0f), new Point3(0.095f, 0.12f, 0.095f), StructurePaint.Lamp);
        part.With(StructureShape.Rod, foot + new Point3(0f, 0.16f, 0f), new Point3(0.075f, 0.025f, 0.075f), StructurePaint.Tin);
    }

    /// <summary>The little gear box the key goes into.</summary>
    private static void AddKeyHousing(List<StructurePart> parts, Point3 key, float size, float order)
    {
        var box = new StructurePart("Gear box", key + new Point3(-0.05f, 0f, 0f), order);
        box.With(StructureShape.Block, default, new Point3(0.1f, size, size * 1.5f), StructurePaint.Tin);
        box.With(StructureShape.Rod, new Point3(0.05f, 0f, 0f), new Point3(size * 0.7f, 0.03f, size * 0.7f), StructurePaint.Cream, new Point3(0f, 0f, 90f));
        parts.Add(box);
    }

    private static float Jitter(Random random, float most) => (((float)random.NextDouble() * 2f) - 1f) * most;
}
