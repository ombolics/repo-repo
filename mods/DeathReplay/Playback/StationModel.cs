using System.Collections.Generic;
using UnityEngine;

namespace DeathReplay.Playback;

/// <summary>
/// The body of the replay station: the truck's own monitor, stretched to a wide picture, on two posts with a foot. Its origin is
/// on the floor and forward points into the back.
/// </summary>
internal sealed class StationModel
{
    /// <summary>Height of the middle of the picture above the floor.</summary>
    public const float ScreenHeight = 1.62f;

    // Measured on the mesh "Truck Screen" (v0.5.4): its front looks along -x, its width lies along z.
    private const float MeshOpeningWidth = 4.02f;
    private const float MeshOpeningHeight = 2.96f;
    private const float MeshOpeningMiddle = 0.75f;
    private const float MeshStripMiddle = -1.352f;
    private const float MeshStripHeight = 0.57f;
    private const float MeshPanel = -0.612f;
    private const float MeshWidth = 4.76f;
    private const float MeshDepthScale = 0.35f;
    private const float Tilt = 4f;

    private readonly Transform _root;
    private readonly List<Material> _materials = new();
    private readonly Material _steel;

    public StationModel(Transform root, float width)
    {
        _root = root;
        _steel = Paint(new Color(0.09f, 0.09f, 0.1f), 0.45f, 0.6f);
        float height = width * 9f / 16f;

        Screen = new GameObject("Screen").transform;
        Screen.SetParent(root, false);
        Screen.localPosition = new Vector3(0f, ScreenHeight, 0f);
        Screen.localRotation = Quaternion.Euler(Tilt, 0f, 0f);

        BuildFrame(width, height);
        BuildStand(width);
        AddCollider(width);
    }

    /// <summary>Middle of the picture; forward points into the monitor.</summary>
    public Transform Screen { get; }

    /// <summary>Middle of the narrow lower display, measured down from the middle of the picture.</summary>
    public float StripOffset { get; private set; }

    public float StripHeight { get; private set; }

    public Material Paint(Color color, float gloss, float metal)
    {
        var material = new Material(Shader.Find("Standard")) { color = color };
        material.SetFloat("_Glossiness", gloss);
        material.SetFloat("_Metallic", metal);
        _materials.Add(material);
        return material;
    }

    /// <summary>A material that shines by itself; change the colour with <see cref="Shine"/>.</summary>
    public Material Tube()
    {
        Material material = Paint(Color.black, 0.6f, 0f);
        material.EnableKeyword("_EMISSION");
        return material;
    }

    public static void Shine(Material tube, Color color, float strength) => tube.SetColor("_EmissionColor", color * strength);

    public Transform Box(Transform parent, Material material, Vector3 position, Vector3 size)
    {
        Transform box = Shape(PrimitiveType.Cube, parent, material);
        box.localPosition = position;
        box.localScale = size;
        return box;
    }

    /// <summary>A round bar between two points.</summary>
    public Transform Bar(Transform parent, Material material, Vector3 from, Vector3 to, float radius)
    {
        Transform bar = Shape(PrimitiveType.Cylinder, parent, material);
        bar.localPosition = (from + to) / 2f;
        bar.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        bar.localScale = new Vector3(radius * 2f, Vector3.Distance(from, to) / 2f, radius * 2f);
        return bar;
    }

    public void Release()
    {
        foreach (Material material in _materials)
        {
            Object.Destroy(material);
        }

        _materials.Clear();
    }

    private static Transform Shape(PrimitiveType type, Transform parent, Material material)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(shape.GetComponent<Collider>()); // the station has one simple collider of its own
        shape.GetComponent<Renderer>().sharedMaterial = material;
        shape.transform.SetParent(parent, false);
        return shape.transform;
    }

    private void BuildFrame(float width, float height)
    {
        float wide = width / MeshOpeningWidth;
        float tall = height / MeshOpeningHeight;
        StripOffset = (MeshOpeningMiddle - MeshStripMiddle) * tall;
        StripHeight = MeshStripHeight * tall;

        MeshFilter? original = GameLook.TruckMonitor();
        if (original)
        {
            var frame = new GameObject("Frame").transform;
            frame.gameObject.AddComponent<MeshFilter>().sharedMesh = original!.sharedMesh;
            frame.gameObject.AddComponent<MeshRenderer>().sharedMaterials = original.GetComponent<Renderer>().sharedMaterials;
            frame.SetParent(Screen, false);
            frame.localRotation = Quaternion.Euler(0f, -90f, 0f); // the mesh's -x to the viewer
            frame.localScale = new Vector3(MeshDepthScale, tall, wide);
            frame.localPosition = new Vector3(0f, -MeshOpeningMiddle * tall, -MeshPanel * MeshDepthScale);
            return;
        }

        // Only if a game update removes that monitor: a plain box of the same size.
        Plugin.Log.LogWarning("The truck's monitor was not found; the station gets a plain one.");
        float body = height + StripHeight + 0.24f;
        float middle = -(StripHeight + 0.08f) / 2f;
        Box(Screen, _steel, new Vector3(0f, middle, 0.09f), new Vector3(width + 0.16f, body, 0.16f));
    }

    private void BuildStand(float width)
    {
        float side = width * 0.36f;
        const float behind = 0.2f;
        Box(_root, _steel, new Vector3(0f, 0.03f, 0.08f), new Vector3(width * 0.95f, 0.06f, 0.62f));
        for (int s = -1; s <= 1; s += 2)
        {
            Bar(_root, _steel, new Vector3(s * side, 0.05f, behind), new Vector3(s * side, 2.75f, behind), 0.035f);
            Box(_root, _steel, new Vector3(s * side, 0.09f, behind), new Vector3(0.16f, 0.06f, 0.16f));
        }

        Bar(_root, _steel, new Vector3(-side, 0.45f, behind), new Vector3(side, 0.45f, behind), 0.025f);
    }

    private void AddCollider(float width)
    {
        var body = _root.gameObject.AddComponent<BoxCollider>();
        body.center = new Vector3(0f, 1.15f, 0.12f);
        body.size = new Vector3(width / MeshOpeningWidth * MeshWidth, 2.2f, 0.45f);
    }
}
