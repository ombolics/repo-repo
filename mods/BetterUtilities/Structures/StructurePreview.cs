using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>The outline of the structure while the player aims, drawn like the decoy's aim line; red when it does not fit.</summary>
internal sealed class StructurePreview
{
    private static readonly Color Fits = new(1f, 0.55f, 0.12f, 0.85f);
    private static readonly Color Blocked = new(1f, 0.08f, 0.05f, 0.85f);

    private GameObject? _root;
    private LineRenderer _line = null!;
    private Material? _material;

    /// <param name="pose">Where it would stand.</param>
    /// <param name="fits">Whether it can be built there.</param>
    /// <param name="beam">Material to draw with; a copy is made. Null for a plain line.</param>
    public void Show(StructurePose pose, bool fits, Material? beam)
    {
        EnsureBuilt(beam);
        Quaternion lie = StructureBody.RotationOf(pose);
        Vector3 origin = pose.Position.ToVector();
        Vector3[] corners = pose.Kind == StructureKind.Bridge ? BridgePath() : TowerPath(pose.Height);
        for (int i = 0; i < corners.Length; i++)
        {
            corners[i] = origin + (lie * corners[i]);
        }

        _line.positionCount = corners.Length;
        _line.SetPositions(corners);
        _line.startColor = _line.endColor = fits ? Fits : Blocked;
        _line.widthMultiplier = 0.035f + (0.012f * Mathf.Sin(Time.time * 7f));
        _material!.mainTextureOffset = new Vector2(-Time.time * 2f, 0f);
    }

    public void Hide()
    {
        if (_root != null)
        {
            Object.Destroy(_root);
            Object.Destroy(_material);
            _root = null;
            _material = null;
        }
    }

    private static Vector3[] BridgePath()
    {
        const float X = StructurePose.BridgeWidth / 2f;
        const float Z = StructurePose.BridgeLength;
        const float Y = StructureBlueprint.DeckTop + 0.03f;
        return new Vector3[] { new(-X, Y, 0f), new(-X, Y, Z), new(X, Y, Z), new(X, Y, 0f), new(-X, Y, 0f), new(X, Y, Z) };
    }

    // One line along all edges of the box.
    private static Vector3[] TowerPath(float height)
    {
        const float X = StructurePose.TowerWidth / 2f;
        const float Y = 0.04f;
        return new Vector3[]
        {
            new(-X, Y, -X), new(-X, Y, X), new(X, Y, X), new(X, Y, -X), new(-X, Y, -X),
            new(-X, height, -X), new(-X, height, X), new(-X, Y, X), new(-X, height, X),
            new(X, height, X), new(X, Y, X), new(X, height, X), new(X, height, -X), new(X, Y, -X), new(X, height, -X), new(-X, height, -X),
        };
    }

    private void EnsureBuilt(Material? beam)
    {
        if (_root != null)
        {
            return;
        }

        _material = beam != null ? new Material(beam) : new Material(Shader.Find("Sprites/Default"));
        _root = new GameObject("Structure preview");
        _line = _root.AddComponent<LineRenderer>();
        _line.sharedMaterial = _material;
        _line.useWorldSpace = true;
        _line.startWidth = _line.endWidth = 1f;
        _line.textureMode = LineTextureMode.Tile;
        _line.numCornerVertices = 2;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;
    }
}
