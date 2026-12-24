using System.Collections.Generic;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>
/// A structure in the level, on every machine: pops up, carries whoever stands on it, shakes when its time runs out and falls
/// apart. Players move on their own machine and valuables on the host, so all of them need the solid part.
/// </summary>
internal sealed class StructureBody : MonoBehaviour
{
    private readonly List<(Transform Part, float Order)> _parts = new();
    private readonly List<(Transform Arm, int Stage, float Lean)> _arms = new();
    private readonly List<Material> _bulbs = new();
    private Transform _show = null!;
    private Transform? _platformShow;
    private Transform? _spring;
    private Transform _key = null!;
    private Rigidbody? _platform;
    private Light _light = null!;
    private StructureAudio _audio = null!;
    private StructurePose _pose;
    private float _nextCreak;
    private bool _unfolded;
    private bool _finished;

    public StructureLife Life { get; private set; } = null!;

    /// <summary>The middle of the surface to stand on.</summary>
    public Vector3 Centre => _pose.Kind == StructureKind.Bridge
        ? transform.TransformPoint(new Vector3(0f, 0f, StructurePose.BridgeLength / 2f))
        : transform.position + (Vector3.up * (_pose.Height * StructureMotion.Rise(Life.Age)));

    public static StructureBody Build(StructurePose pose, float seconds, StructureAudio audio)
    {
        var root = new GameObject("Structure " + pose.Kind);
        root.transform.SetPositionAndRotation(pose.Position.ToVector(), RotationOf(pose));
        var body = root.AddComponent<StructureBody>();
        body._pose = pose;
        body._audio = audio;
        body.Life = new StructureLife(seconds);
        body._show = DecoyModel.Pivot("Show", root.transform, Vector3.zero);
        if (pose.Kind == StructureKind.Bridge)
        {
            body.BuildBridge();
        }
        else
        {
            body.BuildTower();
        }

        body.Pose();
        audio.Unfold(body.Centre);
        StructureDust.Burst(body.DustCentre(), root.transform.rotation, body.DustArea(), 30, 1.6f);
        return body;
    }

    public static Quaternion RotationOf(StructurePose pose) => Quaternion.Euler(-pose.Slope, pose.Yaw, 0f);

    /// <summary>Falls apart; whoever stands on it falls too.</summary>
    public void Collapse()
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        _audio.Collapse(Centre);
        StructureDust.Burst(DustCentre(), transform.rotation, DustArea(), 90, 2.6f);
        SemiFunc.CameraShakeImpactDistance(Centre, 4f, 0.15f, 2f, 9f);
        foreach (Material bulb in _bulbs)
        {
            bulb.color = Color.black;
            bulb.SetColor("_EmissionColor", Color.black);
        }

        Vector3 centre = Centre;
        foreach ((Transform part, _) in _parts)
        {
            part.localScale = Vector3.one;
            DecoyDebris.Release(part, centre);
        }

        foreach ((Transform arm, _, _) in _arms)
        {
            arm.localScale = Vector3.one;
            DecoyDebris.Release(arm, centre);
        }

        Destroy(gameObject);
    }

    /// <summary>Gone without a trace.</summary>
    public void Vanish()
    {
        _finished = true;
        Destroy(gameObject);
    }

    private void BuildBridge()
    {
        var deck = gameObject.AddComponent<BoxCollider>();
        const float Thickness = 0.2f;
        deck.center = new Vector3(0f, StructureBlueprint.DeckTop - (Thickness / 2f), StructurePose.BridgeLength / 2f);
        deck.size = new Vector3(StructurePose.BridgeWidth, Thickness, StructurePose.BridgeLength);
        AddParts(StructureBlueprint.Bridge(), "bridge", _show, true);
        AddKey();
        AddLight(_show, new Vector3(0f, 0.8f, StructurePose.BridgeLength / 2f), 5.5f);
    }

    private void BuildTower()
    {
        AddParts(StructureBlueprint.Foot(), "foot", _show, false);

        // The platform moves through the physics engine, or it would pass through whoever stands on it.
        Transform platform = DecoyModel.Pivot("Platform", transform, Vector3.zero);
        _platform = platform.gameObject.AddComponent<Rigidbody>();
        _platform.isKinematic = true;
        _platform.interpolation = RigidbodyInterpolation.Interpolate;
        var top = platform.gameObject.AddComponent<BoxCollider>();
        top.center = new Vector3(0f, -StructureBlueprint.PlatformThickness / 2f, 0f);
        top.size = new Vector3(StructurePose.TowerWidth, StructureBlueprint.PlatformThickness, StructurePose.TowerWidth);
        _platformShow = DecoyModel.Pivot("Platform show", platform, Vector3.zero);
        AddParts(StructureBlueprint.Platform(), "platform", _platformShow, false);
        AddLight(_platformShow, new Vector3(0f, 0.55f, 0f), 4.5f);

        // Bars and spring are made for the full height and squeezed while it is lower.
        string height = "@" + Mathf.RoundToInt(_pose.Height * 100f);
        _spring = StructureParts.Create(StructureBlueprint.Spring(_pose.Height), _show, "spring" + height, _bulbs);
        _parts.Add((_spring, -1f));
        for (int stage = 0; stage < StructureBlueprint.ArmStages; stage++)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float lean in new[] { -1f, 1f })
                {
                    StructurePart bar = StructureBlueprint.ArmBar(_pose.Height, side, lean);
                    _arms.Add((StructureParts.Create(bar, _show, (lean > 0f ? "tin bar" : "cream bar") + height, _bulbs), stage, lean));
                }
            }
        }

        AddKey();
    }

    private void AddParts(IReadOnlyList<StructurePart> parts, string list, Transform parent, bool pops)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            Transform part = StructureParts.Create(parts[i], parent, StructureParts.KeyOf(list, i), _bulbs);
            _parts.Add((part, pops ? parts[i].Order : -1f));
        }
    }

    private void AddKey()
    {
        _key = StructureParts.Create(StructureBlueprint.Key(), _show, "key", _bulbs);
        _key.localPosition = StructureBlueprint.KeyOf(_pose.Kind).ToVector();
        _parts.Add((_key, -1f));
    }

    private void AddLight(Transform parent, Vector3 position, float range)
    {
        _light = DecoyModel.Pivot("Light", parent, position).gameObject.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.range = range;
        _light.shadows = LightShadows.None;
    }

    private Vector3 DustCentre() => _pose.Kind == StructureKind.Bridge ? Centre : transform.position + (Vector3.up * 0.15f);

    private Vector3 DustArea() => _pose.Kind == StructureKind.Bridge
        ? new Vector3(StructurePose.BridgeWidth, 0.15f, StructurePose.BridgeLength)
        : new Vector3(StructurePose.TowerWidth, 0.2f, StructurePose.TowerWidth);

    private void FixedUpdate()
    {
        if (_platform != null && !_finished)
        {
            _platform.MovePosition(transform.position + (Vector3.up * PlatformHeight()));
        }
    }

    private float PlatformHeight() => Mathf.Max(0.03f, _pose.Height * StructureMotion.Rise(Life.Age));

    private void Update()
    {
        if (_finished)
        {
            return;
        }

        Pose();
        Warn();
    }

    private void Pose()
    {
        float age = Life.Age;
        if (!_unfolded)
        {
            // Only settled after a pass at full size, however long the last frame took.
            _unfolded = age >= StructureLife.UnfoldSeconds;
            foreach ((Transform part, float order) in _parts)
            {
                if (order >= 0f)
                {
                    part.localScale = Vector3.one * Mathf.Max(0.001f, StructureMotion.Pop(age, order));
                }
            }
        }

        _key.localRotation = Quaternion.Euler(StructureMotion.KeyTurn(age, Life.Seconds), 0f, 0f);
        if (_platform != null)
        {
            float height = _platform.transform.localPosition.y;
            float spring = StructureBlueprint.SpringLength(height);
            _spring!.localPosition = new Vector3(0f, StructureBlueprint.FootTop + (spring / 2f), 0f);
            _spring.localScale = new Vector3(1f, spring / StructureBlueprint.SpringLength(_pose.Height), 1f);
            foreach ((Transform arm, int stage, float lean) in _arms)
            {
                (float middle, float angle, float length) = StructureBlueprint.Arm(height, stage);
                Vector3 position = arm.localPosition;
                position.y = middle;
                arm.localPosition = position;
                arm.localRotation = Quaternion.Euler(angle * lean, 0f, 0f);
                arm.localScale = new Vector3(1f, 1f, length / StructureBlueprint.Arm(_pose.Height, stage).Length);
            }
        }
    }

    /// <summary>Calm lamps while it holds; then they blink red, it shakes and creaks more and more.</summary>
    private void Warn()
    {
        float danger = Life.Danger;
        bool alarm = Life.Phase >= StructurePhase.Creaking;
        float blink = alarm ? Mathf.Clamp01(Mathf.Sin(Time.time * Mathf.Lerp(9f, 24f, danger)) * 3f) : 0.55f;
        Color glow = alarm ? new Color(1f, 0.18f, 0.08f) : new Color(1f, 0.68f, 0.28f);
        _light.color = glow;
        _light.intensity = 1.2f * blink;
        foreach (Material bulb in _bulbs)
        {
            bulb.color = Color.Lerp(glow * 0.25f, glow, blink);
            bulb.SetColor("_EmissionColor", glow * (2f * blink));
        }

        // Only the picture shakes, not the ground under the players.
        float shake = danger * danger;
        float beat = Time.time * 31f;
        var offset = new Vector3(Mathf.Sin(beat) * 0.022f, 0f, Mathf.Cos(beat * 0.83f) * 0.018f) * shake;
        Quaternion tilt = Quaternion.Euler(Mathf.Sin(beat * 0.71f) * 0.9f * shake, 0f, Mathf.Cos(beat * 0.57f) * 0.9f * shake);
        _show.localPosition = offset;
        _show.localRotation = tilt;
        if (_platformShow != null)
        {
            _platformShow.localPosition = offset * 1.6f;
            _platformShow.localRotation = tilt;
        }

        if (alarm && Life.Phase != StructurePhase.Over && Life.Age >= _nextCreak)
        {
            _audio.Creak(Centre, danger);
            _nextCreak = Life.Age + Mathf.Lerp(1.3f, 0.55f, danger);
        }
    }
}
