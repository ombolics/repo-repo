using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// The decoy's look: a wind-up tin Semibot, dented and dirty, with big eyes, a jaw that flaps, a warning lamp and a key in its
/// back. Built from code with few, flat-shaded faces and a coarse texture, so it sits next to the game's own props. Uses the
/// engine's "Standard" shader, which the game's world uses too (it knows the rooms' fog). About 0.5 m high; its feet are at the origin.
/// </summary>
internal sealed class DecoyModel
{
    public const float Height = 0.46f;
    public const float Radius = 0.16f;

    private const int Sides = 10;

    private static readonly Color Tin = new(0.80f, 0.27f, 0.13f);
    private static readonly Color Cream = new(0.80f, 0.74f, 0.58f);
    private static readonly Color Rubber = new(0.10f, 0.10f, 0.11f);
    private static readonly Color Steel = new(0.50f, 0.51f, 0.54f);
    private static readonly Color Dust = new(0.52f, 0.47f, 0.40f);
    private static readonly Color EyeWhite = new(0.95f, 0.93f, 0.84f);

    private static Texture2D? _grime;
    private static Material[]? _materials;

    private readonly List<Transform> _loose = new();
    private Material _bulb = null!;

    /// <summary>The paints of our toy maker; the structures use them too.</summary>
    internal enum Look
    {
        Tin,
        Cream,
        Rubber,
        Steel,
        Eye,
        Pupil,
        Dust,
    }

    public Transform Root { get; private set; } = null!;

    /// <summary>Everything above the mouth; tilts back when the decoy talks.</summary>
    public Transform Jaw { get; private set; } = null!;

    public Transform Key { get; private set; } = null!;

    public Transform LeftArm { get; private set; } = null!;

    public Transform RightArm { get; private set; } = null!;

    public Transform Antenna { get; private set; } = null!;

    public Light Lamp { get; private set; } = null!;

    /// <summary>The parts that fly off when it breaks.</summary>
    public IReadOnlyList<Transform> LooseParts => _loose;

    public static DecoyModel Create(Transform parent)
    {
        var model = new DecoyModel { Root = Pivot("Decoy model", parent, Vector3.zero) };
        model.Build();
        return model;
    }

    /// <summary>Lamp brightness, 0 (off) to 1.</summary>
    public void Glow(float strength)
    {
        Lamp.enabled = strength > 0.01f;
        Lamp.intensity = 1.3f * strength;
        _bulb.color = Color.Lerp(new Color(0.30f, 0.03f, 0.02f), new Color(1f, 0.25f, 0.12f), strength);
        _bulb.SetColor("_EmissionColor", new Color(1f, 0.16f, 0.06f) * (2f * strength));
    }

    /// <summary>For the one in the player's hand, right in front of the flashlight.</summary>
    public void CastNoShadow()
    {
        foreach (Renderer renderer in Root.GetComponentsInChildren<Renderer>())
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void Build()
    {
        // A heavy rubber foot under a tin barrel: a toy that stands up again.
        Lathe("Foot", Root, Look.Rubber, (0f, 0f), (0.085f, 0f), (0.135f, 0.03f), (0.15f, 0.065f), (0.14f, 0.09f));
        Lathe("Body", Root, Look.Tin, (0.135f, 0.085f), (0.158f, 0.13f), (0.160f, 0.20f), (0.150f, 0.245f));
        Lathe("Belt", Root, Look.Cream, (0.158f, 0.135f), (0.166f, 0.14f), (0.166f, 0.165f), (0.159f, 0.17f));
        Lathe("Collar", Root, Look.Steel, (0.152f, 0.243f), (0.156f, 0.25f), (0.150f, 0.262f), (0.10f, 0.262f), (0f, 0.255f));

        // The mouth is the dark gap between the lower and the upper half of the head.
        Lathe("Throat", Root, Look.Rubber, (0.12f, 0.255f), (0.125f, 0.30f), (0f, 0.30f));
        Jaw = Pivot("Head", Root, new Vector3(0f, 0.275f, -0.13f));
        Transform head = Pivot("Head shell", Jaw, new Vector3(0f, -0.275f, 0.13f));
        Lathe("Rim", head, Look.Steel, (0f, 0.279f), (0.150f, 0.275f), (0.158f, 0.282f), (0.154f, 0.297f));
        Lathe("Dome", head, Look.Tin, (0.153f, 0.293f), (0.150f, 0.345f), (0.128f, 0.40f), (0.085f, 0.435f), (0.035f, 0.45f), (0f, 0.452f));
        _loose.Add(Jaw);

        // One eye looks slightly elsewhere: cheap toy.
        Eye(head, new Vector3(-0.062f, 0.350f, 0.118f), 0.050f, new Vector3(0.15f, 0.05f, 1f));
        Eye(head, new Vector3(0.062f, 0.356f, 0.116f), 0.043f, new Vector3(0.25f, 0.3f, 1f));

        Antenna = Pivot("Antenna", head, new Vector3(0.03f, 0.442f, -0.03f));
        Lathe("Rod", Antenna, Look.Steel, (0.007f, 0f), (0.006f, 0.085f));
        GameObject bulb = Lathe("Bulb", Antenna, Look.Tin, (0.011f, 0.08f), (0.024f, 0.092f), (0.025f, 0.112f), (0.014f, 0.128f), (0f, 0.132f));
        _bulb = new Material(bulb.GetComponent<Renderer>().sharedMaterial) { name = "Decoy bulb", mainTexture = null };
        _bulb.EnableKeyword("_EMISSION");
        bulb.GetComponent<Renderer>().sharedMaterial = _bulb;
        bulb.AddComponent<Owned>().Asset = _bulb;
        Lamp = Pivot("Lamp", Antenna, new Vector3(0f, 0.16f, 0f)).gameObject.AddComponent<Light>();
        Lamp.type = LightType.Point;
        Lamp.color = new Color(1f, 0.28f, 0.14f);
        Lamp.range = 4f;
        Lamp.shadows = LightShadows.None;
        Glow(0f);

        LeftArm = Arm(-1f);
        RightArm = Arm(1f);

        Key = Pivot("Key", Root, new Vector3(0f, 0.19f, -0.15f));
        Box("Shaft", Key, Look.Steel, new Vector3(0f, 0f, -0.035f), new Vector3(0.018f, 0.018f, 0.075f));
        Box("Left wing", Key, Look.Steel, new Vector3(-0.034f, 0f, -0.075f), new Vector3(0.045f, 0.05f, 0.012f));
        Box("Right wing", Key, Look.Steel, new Vector3(0.034f, 0f, -0.075f), new Vector3(0.045f, 0.05f, 0.012f));
        _loose.Add(Key);
    }

    private static void Eye(Transform head, Vector3 position, float size, Vector3 look)
    {
        Transform eye = Pivot("Eye", head, position);
        eye.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(90f, 0f, 0f); // the lathe's axis points forward
        Lathe("Ball", eye, Look.Eye, (size, -0.02f), (size, 0f), (size * 0.8f, size * 0.42f), (size * 0.42f, size * 0.62f), (0f, size * 0.66f));
        Lathe("Pupil", eye, Look.Pupil, (size * 0.44f, size * 0.60f), (size * 0.36f, size * 0.70f), (0f, size * 0.74f));
    }

    private Transform Arm(float side)
    {
        Transform arm = Pivot(side < 0f ? "Left arm" : "Right arm", Root, new Vector3(0.155f * side, 0.215f, 0f));
        arm.localRotation = Quaternion.Euler(0f, 0f, -35f * side);
        Box("Bar", arm, Look.Steel, new Vector3(0.05f * side, 0f, 0f), new Vector3(0.11f, 0.018f, 0.018f));
        Box("Hand", arm, Look.Cream, new Vector3(0.115f * side, 0f, 0f), new Vector3(0.045f, 0.05f, 0.045f));
        _loose.Add(arm);
        return arm;
    }

    internal static Transform Pivot(string name, Transform parent, Vector3 position)
    {
        var pivot = new GameObject(name);
        pivot.layer = parent.gameObject.layer;
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = position;
        return pivot.transform;
    }

    private static GameObject Part(string name, Transform parent, Look look, Mesh mesh)
    {
        GameObject part = Pivot(name, parent, Vector3.zero).gameObject;
        mesh.name = "Decoy " + name;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = Materials()[(int)look];
        part.AddComponent<Owned>().Asset = mesh;
        return part;
    }

    /// <summary>A body of revolution from (radius, height) pairs, bottom to top, with hard edges between the faces.</summary>
    private static GameObject Lathe(string name, Transform parent, Look look, params (float Radius, float Height)[] profile)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int ring = 0; ring + 1 < profile.Length; ring++)
        {
            for (int side = 0; side < Sides; side++)
            {
                float u0 = side / (float)Sides;
                float u1 = (side + 1) / (float)Sides;
                Quad(vertices, uvs, triangles,
                    (On(u0, profile[ring]), Uv(u0, profile[ring])), (On(u0, profile[ring + 1]), Uv(u0, profile[ring + 1])),
                    (On(u1, profile[ring + 1]), Uv(u1, profile[ring + 1])), (On(u1, profile[ring]), Uv(u1, profile[ring])));
            }
        }

        return Part(name, parent, look, Finish(vertices, uvs, triangles));

        static Vector3 On(float turn, (float Radius, float Height) p) =>
            new(Mathf.Sin(turn * 2f * Mathf.PI) * p.Radius, p.Height, Mathf.Cos(turn * 2f * Mathf.PI) * p.Radius);

        static Vector2 Uv(float turn, (float Radius, float Height) p) => new(turn * 2f, (p.Height + p.Radius) * 2.2f);
    }

    private static void Box(string name, Transform parent, Look look, Vector3 centre, Vector3 size)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
        {
            Vector3 up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, n);
            Quad(vertices, uvs, triangles,
                (At(n - right - up), new Vector2(0f, 0f)), (At(n - right + up), new Vector2(0f, 0.3f)),
                (At(n + right + up), new Vector2(0.3f, 0.3f)), (At(n + right - up), new Vector2(0.3f, 0f)));
        }

        Part(name, parent, look, Finish(vertices, uvs, triangles));

        Vector3 At(Vector3 corner) => centre + Vector3.Scale(corner, size * 0.5f);
    }

    // Corners in clockwise order as seen from outside.
    private static void Quad(
        List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
        (Vector3 P, Vector2 Uv) a, (Vector3 P, Vector2 Uv) b, (Vector3 P, Vector2 Uv) c, (Vector3 P, Vector2 Uv) d)
    {
        int first = vertices.Count;
        vertices.AddRange(new[] { a.P, b.P, c.P, d.P });
        uvs.AddRange(new[] { a.Uv, b.Uv, c.Uv, d.Uv });
        triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
    }

    private static Mesh Finish(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); // no shared vertices, so every face keeps its own
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static Material PaintOf(Look look) => Materials()[(int)look];

    private static Material[] Materials()
    {
        if (_materials != null && _materials[0])
        {
            return _materials;
        }

        Shader shader = Shader.Find("Standard");
        if (!shader)
        {
            throw new InvalidOperationException("The shader 'Standard' is not part of this game build.");
        }

        _materials = new[]
        {
            Paint(Tin, 0.35f, 0.30f), Paint(Cream, 0.1f, 0.25f), Paint(Rubber, 0f, 0.15f), Paint(Steel, 0.6f, 0.40f),
            Paint(EyeWhite, 0f, 0.70f, false), Paint(new Color(0.02f, 0.02f, 0.02f), 0f, 0.80f, false),
            Paint(Dust, 0f, 0f),
        };
        return _materials;

        Material Paint(Color color, float metal, float gloss, bool dirty = true)
        {
            var material = new Material(shader) { name = "Decoy paint", color = color, hideFlags = HideFlags.HideAndDontSave };
            material.mainTexture = dirty ? Grime() : null;
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Glossiness", gloss);
            return material;
        }
    }

    /// <summary>Dirt, chips and scratches in coarse pixels; tinted by each material's colour.</summary>
    private static Texture2D Grime()
    {
        if (_grime != null && _grime)
        {
            return _grime;
        }

        const int Size = 64;
        var random = new System.Random(7);
        var shade = new float[Size, Size];
        for (int x = 0; x < Size; x++)
        {
            float streak = Mathf.PerlinNoise(x * 0.35f, 3f);
            for (int y = 0; y < Size; y++)
            {
                float blotch = Mathf.PerlinNoise(x * 0.11f, (y * 0.09f) + 20f);
                float grain = (float)random.NextDouble();
                shade[x, y] = 0.98f - (0.45f * Mathf.Clamp01((blotch - 0.45f) * 2.5f)) - (0.22f * streak * streak) - (0.10f * grain);
            }
        }

        for (int i = 0; i < 26; i++)
        {
            int x = random.Next(Size);
            int y = random.Next(Size);
            int step = random.Next(-1, 2);
            float tone = i % 3 == 0 ? 1.1f : 0.32f; // bare metal or rust
            for (int l = random.Next(3, 11); l > 0; l--)
            {
                shade[(x + (l * step) + Size) % Size, (y + l) % Size] = tone;
            }
        }

        var pixels = new Color[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float s = Mathf.Round(Mathf.Clamp(shade[i % Size, i / Size], 0.15f, 1f) * 12f) / 12f;
            pixels[i] = new Color(s, s * Mathf.Lerp(0.90f, 1f, s), s * Mathf.Lerp(0.78f, 1f, s)); // dirt is brown
        }

        _grime = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
        {
            name = "Decoy grime",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave,
        };
        _grime.SetPixels(pixels);
        _grime.Apply(true);
        return _grime;
    }

    /// <summary>Meshes and materials made in code are not collected with their object, so the part that shows one also removes it.</summary>
    internal sealed class Owned : MonoBehaviour
    {
        public UnityEngine.Object? Asset;

        private void OnDestroy() => Destroy(Asset);
    }
}
