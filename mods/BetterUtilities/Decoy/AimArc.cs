using System.Collections.Generic;
using BetterUtilities.Core.Decoy;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// Shows where the decoy will go while the player aims: a line along its path and a pulsing ring where it hits. Drawn with the
/// material of the game's grab beam if it is given one, so it looks like the Semibot's own tool.
/// </summary>
internal sealed class AimArc
{
    private const int RingPoints = 28;
    private const float MaxSeconds = 3f;
    private const int StepsPerPoint = 2;

    private readonly List<Point3> _path = new();
    private readonly Vector3[] _drawn = new Vector3[(int)(MaxSeconds / 0.01f)];
    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private GameObject? _root;
    private LineRenderer _line = null!;
    private LineRenderer _ring = null!;
    private LineRenderer _core = null!;
    private Material? _material;

    /// <summary>What the decoy bounces off: the level, loose objects and doors.</summary>
    public static int Obstacles => LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectHinge");

    /// <param name="origin">Where the decoy starts.</param>
    /// <param name="velocity">Its launch velocity.</param>
    /// <param name="handOffset">Shifts the start of the line to the hand that holds the decoy.</param>
    /// <param name="ignored">Colliders the decoy passes through.</param>
    /// <param name="beam">Material to draw with; a copy is made. Null for a plain line.</param>
    public void Show(Vector3 origin, Vector3 velocity, Vector3 handOffset, Collider[] ignored, Material? beam)
    {
        EnsureBuilt(beam);
        ThrowArc.Trace(_path, origin.ToPoint(), velocity.ToPoint(), Physics.gravity.y, Time.fixedDeltaTime, StepsPerPoint, MaxSeconds);

        int count = 1;
        bool hitSomething = false;
        RaycastHit hit = default;
        _drawn[0] = origin + handOffset;
        for (int i = 1; i < _path.Count && count < _drawn.Length && !hitSomething; i++)
        {
            Vector3 from = _path[i - 1].ToVector();
            Vector3 to = _path[i].ToVector();
            hitSomething = Cast(from, to, ignored, out hit);
            Vector3 end = hitSomething ? from + ((to - from).normalized * hit.distance) : to;

            // The line leaves the hand but soon joins the true path.
            _drawn[count++] = end + (handOffset * Mathf.Clamp01(1f - (i / 8f)));
        }

        _line.positionCount = count;
        _line.SetPositions(_drawn);
        _ring.enabled = _core.enabled = hitSomething;
        if (hitSomething)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.time * 7f));
            Circle(_ring, hit.point, hit.normal, 0.34f + (0.07f * pulse));
            Circle(_core, hit.point, hit.normal, 0.07f);
        }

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

    private bool Cast(Vector3 from, Vector3 to, Collider[] ignored, out RaycastHit nearest)
    {
        nearest = default;
        Vector3 way = to - from;
        int count = Physics.SphereCastNonAlloc(
            from, DecoyModel.Radius, way.normalized, _hits, way.magnitude, Obstacles, QueryTriggerInteraction.Ignore);
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            // Distance 0 without a point means "already inside at the start", which gives no place to mark.
            bool inside = _hits[i].distance <= 0f && _hits[i].point == Vector3.zero;
            if (!inside && System.Array.IndexOf(ignored, _hits[i].collider) < 0 && (!found || _hits[i].distance < nearest.distance))
            {
                nearest = _hits[i];
                found = true;
            }
        }

        return found;
    }

    private void EnsureBuilt(Material? beam)
    {
        if (_root != null)
        {
            return;
        }

        var glow = new Color(1f, 0.55f, 0.12f, 0.85f);
        _material = beam != null ? new Material(beam) : new Material(Shader.Find("Sprites/Default"));
        _root = new GameObject("Decoy aim");
        _line = Line("Path", 0.035f, false, glow);
        _line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.004f), new Keyframe(0.35f, 0.035f), new Keyframe(1f, 0.045f));
        _ring = Line("Ring", 0.035f, true, glow);
        _core = Line("Core", 0.03f, true, glow);
    }

    private LineRenderer Line(string name, float width, bool closed, Color color)
    {
        var holder = new GameObject(name);
        holder.transform.SetParent(_root!.transform, false);
        var line = holder.AddComponent<LineRenderer>();
        line.sharedMaterial = _material;
        line.useWorldSpace = true;
        line.loop = closed;
        line.widthMultiplier = 1f;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.textureMode = LineTextureMode.Tile;
        line.numCornerVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private static void Circle(LineRenderer line, Vector3 centre, Vector3 normal, float radius)
    {
        Quaternion lie = Quaternion.FromToRotation(Vector3.up, normal);
        line.positionCount = RingPoints;
        for (int i = 0; i < RingPoints; i++)
        {
            float angle = i * 2f * Mathf.PI / RingPoints;
            var spoke = new Vector3(Mathf.Cos(angle) * radius, 0.02f, Mathf.Sin(angle) * radius);
            line.SetPosition(i, centre + (lie * spoke));
        }
    }
}
