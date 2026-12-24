using System;
using System.Collections.Generic;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>
/// Makes game objects out of the parts of <see cref="StructureBlueprint"/>. Meshes are kept for the next time: building them takes
/// long enough to be felt as a hitch.
/// </summary>
internal static class StructureParts
{
    private static readonly Dictionary<string, List<(StructurePaint Paint, Mesh Mesh)>> _known = new();
    private static readonly Dictionary<StructurePaint, Material> _woods = new();
    private static Texture2D? _grain;

    /// <summary>Does the slow work ahead of time.</summary>
    public static void Prepare()
    {
        MeshesOf(StructureBlueprint.Bridge(), "bridge");
        MeshesOf(StructureBlueprint.Platform(), "platform");
        MeshesOf(StructureBlueprint.Foot(), "foot");
        MaterialOf(StructurePaint.Wood);
    }

    /// <param name="part">What to build.</param>
    /// <param name="parent">Where; the part keeps its own place in there.</param>
    /// <param name="key">Name of this very shape; the same key gives the same meshes.</param>
    /// <param name="bulbs">Gets the material of every lamp, so that it can blink.</param>
    public static Transform Create(StructurePart part, Transform parent, string key, List<Material> bulbs)
    {
        Transform pivot = DecoyModel.Pivot(part.Name, parent, part.Centre.ToVector());
        pivot.localRotation = Quaternion.Euler(part.Turn.ToVector());
        foreach ((StructurePaint paint, Mesh mesh) in Meshes(part, key))
        {
            GameObject piece = DecoyModel.Pivot(paint.ToString(), pivot, Vector3.zero).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            if (paint == StructurePaint.Lamp)
            {
                var bulb = new Material(MaterialOf(StructurePaint.Tin)) { name = "Structure bulb", mainTexture = null };
                bulb.EnableKeyword("_EMISSION");
                renderer.sharedMaterial = bulb;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                piece.AddComponent<DecoyModel.Owned>().Asset = bulb;
                bulbs.Add(bulb);
            }
            else
            {
                renderer.sharedMaterial = MaterialOf(paint);
            }
        }

        return pivot;
    }

    /// <summary>The key of a part in one of the fixed lists.</summary>
    public static string KeyOf(string list, int index) => list + index;

    private static void MeshesOf(IReadOnlyList<StructurePart> parts, string list)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            Meshes(parts[i], KeyOf(list, i));
        }
    }

    private static List<(StructurePaint Paint, Mesh Mesh)> Meshes(StructurePart part, string key)
    {
        if (_known.TryGetValue(key, out List<(StructurePaint, Mesh)> known) && known.TrueForAll(m => m.Item2))
        {
            return known;
        }

        var shapes = new Dictionary<StructurePaint, StructureMesh>();
        foreach (StructureSolid solid in part.Solids)
        {
            if (!shapes.TryGetValue(solid.Paint, out StructureMesh shape))
            {
                shapes[solid.Paint] = shape = new StructureMesh();
            }

            shape.Add(solid, (part.Centre.X * 1.3f) + (part.Centre.Z * 2.1f));
        }

        var made = new List<(StructurePaint, Mesh)>();
        foreach (KeyValuePair<StructurePaint, StructureMesh> shape in shapes)
        {
            made.Add((shape.Key, Upload(shape.Value, "Structure " + key)));
        }

        _known[key] = made;
        return made;
    }

    private static Mesh Upload(StructureMesh shape, string name)
    {
        var vertices = new Vector3[shape.Vertices.Count];
        var uvs = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = shape.Vertices[i].ToVector();
            uvs[i] = new Vector2(shape.Uvs[i].U, shape.Uvs[i].V);
        }

        var triangles = new int[shape.Triangles.Count];
        for (int i = 0; i < triangles.Length; i++)
        {
            triangles[i] = shape.Triangles[i];
        }

        var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); // no shared vertices, so every face keeps its own
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material MaterialOf(StructurePaint paint) => paint switch
    {
        StructurePaint.Tin => DecoyModel.PaintOf(DecoyModel.Look.Tin),
        StructurePaint.Cream => DecoyModel.PaintOf(DecoyModel.Look.Cream),
        StructurePaint.Steel => DecoyModel.PaintOf(DecoyModel.Look.Steel),
        StructurePaint.Rubber => DecoyModel.PaintOf(DecoyModel.Look.Rubber),
        StructurePaint.PaleWood => Wooden(paint, new Color(0.68f, 0.53f, 0.35f)),
        StructurePaint.DarkWood => Wooden(paint, new Color(0.40f, 0.28f, 0.17f)),
        StructurePaint.Rope => Wooden(paint, new Color(0.59f, 0.48f, 0.31f)),
        _ => Wooden(paint, new Color(0.56f, 0.40f, 0.24f)),
    };

    private static Material Wooden(StructurePaint paint, Color color)
    {
        if (_woods.TryGetValue(paint, out Material known) && known)
        {
            return known;
        }

        var material = new Material(DecoyModel.PaintOf(DecoyModel.Look.Dust))
        {
            name = "Structure " + paint,
            color = color,
            mainTexture = Grain(),
            hideFlags = HideFlags.HideAndDontSave,
        };
        material.SetFloat("_Glossiness", 0.08f);
        _woods[paint] = material;
        return material;
    }

    private static Texture2D Grain()
    {
        if (_grain != null && _grain)
        {
            return _grain;
        }

        float[,] shade = WoodGrain.Make();
        var pixels = new Color[WoodGrain.Size * WoodGrain.Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float s = shade[i % WoodGrain.Size, i / WoodGrain.Size];
            pixels[i] = new Color(s, s, s);
        }

        _grain = new Texture2D(WoodGrain.Size, WoodGrain.Size, TextureFormat.RGBA32, true)
        {
            name = "Structure wood",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave,
        };
        _grain.SetPixels(pixels);
        _grain.Apply(true);
        return _grain;
    }
}
