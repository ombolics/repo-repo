// Editor script for the Caroler's bundle, not part of any mod. It turns the source model (ASSETS.md: "The Wrapped", CC0) into the
// monster: about 2 m tall, with a hat, a scarf and clips named after the kit's states, including those the source lacks.
//   monster.py bundle Caroler <model>.fbx --with <texture>.png --prepare .claude/skills/new-monster/models/Caroler.cs
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PrepareMonster
{
    private const float Scale = 1.2f;
    private const int FramesPerSecond = 30;

    // Metres per second at which the feet stand still on the floor; the same as WalkClipSpeed and RunClipSpeed in the definition.
    private const float WalkSpeed = 1.5f;
    private const float RunSpeed = 3.5f;

    private static string _folder;
    private static GameObject _model;
    private static AnimationClip[] _source;
    private static Transform[] _bones;
    private static float _lieBack;

    /// <summary>Returns the assets to bundle, the prefab first.</summary>
    public static string[] Run(string path)
    {
        _folder = path.Substring(0, path.LastIndexOf('/'));
        _source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
        _model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        _model.name = "Caroler";

        // Left over from the rig: control shapes without a mesh.
        foreach (Transform child in _model.transform.Cast<Transform>().Where(t => t.name.StartsWith("WGT_")).ToArray())
        {
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        _bones = _model.GetComponentsInChildren<Transform>().Where(t => t != _model.transform).ToArray();
        AnimationClip idle = Source("idle"), fall = Source("slam");
        var assets = new List<string>
        {
            Bake("Idle", idle.length, t => Sample(idle, t)),
            Bake("Walk", 2.7f, t => Stride(idle, Source("walk"), t / 2.7f, 3, WalkSpeed, 2.7f, 0.58f, 0.10f, 0.085f)),
            Bake("Run", 0.62f, t => Stride(idle, Source("run"), t / 0.62f, 1, RunSpeed, 0.62f, 0.36f, 0.26f, 0.065f)),
            Copy("Attack", Source("attack"), 1f),
            Copy("Notice", Source("scream"), 0.9f / Source("scream").length), // the kit's notice beat lasts 0.8 s
            Copy("Stun", fall, 2f / fall.length), // so long is it knocked out
            Bake("Dangle", 1.2f, t => Dangle(idle, t)),
            Bake("Listen", 5f, t => Listen(idle, t)),
            Bake("Death", 1.6f, t => Die(fall, t)),
        };

        // Dressed in the first idle frame, so that everything sits where the eye expects it.
        Sample(idle, 0f);
        Dress();
        SkinnedMeshRenderer skin = _model.GetComponentInChildren<SkinnedMeshRenderer>();
        var bandages = new Material(skin.sharedMaterial) { name = "Bandages" };
        bandages.SetFloat("_Glossiness", 0.08f);
        AssetDatabase.CreateAsset(bandages, $"{_folder}/Bandages.mat");
        skin.sharedMaterial = bandages;
        foreach (Animation old in _model.GetComponentsInChildren<Animation>())
        {
            UnityEngine.Object.DestroyImmediate(old);
        }

        _model.transform.localScale = Vector3.one * Scale;
        string prefab = $"{_folder}/Caroler.prefab";
        PrefabUtility.SaveAsPrefabAsset(_model, prefab);
        UnityEngine.Object.DestroyImmediate(_model);
        assets.Insert(0, prefab);
        return assets.ToArray();
    }

    // ---- animations ------------------------------------------------------------------------------------------------------

    private static AnimationClip Source(string fragment) =>
        _source.First(c => !c.name.StartsWith("__preview__") && c.name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);

    private static void Sample(AnimationClip clip, float time) => clip.SampleAnimation(_model, Mathf.Min(time, clip.length * 0.999f));

    private static string Copy(string name, AnimationClip clip, float stretch) =>
        Bake(name, clip.length * stretch, t => Sample(clip, t / stretch));

    // The source's own steps are far too short for a monster that covers ground (0.3 m/s), so only its upper body is used. The feet
    // follow a path that keeps the ball of the foot fixed on the floor while it carries weight.
    //   part: 0 to 1 through the clip; cycles: left-right pairs in the clip; stance: the share of a cycle a foot is down
    private static void Stride(AnimationClip idle, AnimationClip upper, float part, int cycles, float speed, float length, float stance, float lift, float width)
    {
        Sample(idle, 0f);
        var legs = new Dictionary<string, Quaternion>();
        var flat = new Dictionary<string, Quaternion>();
        var arch = new Dictionary<string, Vector3>();
        foreach (string side in new[] { ".L", ".R" })
        {
            legs["thigh" + side] = Bone("thigh" + side).localRotation;
            legs["shin" + side] = Bone("shin" + side).localRotation;
            flat["foot" + side] = Bone("foot" + side).rotation;
            flat["toe" + side] = Bone("toe" + side).rotation;
            arch[side] = Bone("foot" + side).position - Bone("toe" + side).position;
        }

        float ground = Bone("toe.L").position.y;
        Sample(upper, part * upper.length);
        foreach (KeyValuePair<string, Quaternion> bone in legs)
        {
            Bone(bone.Key).localRotation = bone.Value;
        }

        float cycle = length / cycles;
        float half = speed / Scale * cycle * stance / 2f; // how far in front of and behind the body the foot is down
        float bone1 = Vector3.Distance(Bone("thigh.L").position, Bone("shin.L").position);
        float bone2 = Vector3.Distance(Bone("shin.L").position, Bone("foot.L").position);
        float reach = (bone1 + bone2) * 0.985f;
        float ahead = half + Mathf.Abs(arch[".L"].z);
        float phase = part * cycles;

        // As high as the legs allow, a little lower whenever a foot lands.
        Transform torso = Bone("torso");
        float hip = ground + arch[".L"].y + Mathf.Sqrt((reach * reach) - (ahead * ahead)) - 0.012f + (0.012f * Mathf.Cos(phase * Mathf.PI * 4f));
        Vector3 middle = (Bone("thigh.L").position + Bone("thigh.R").position) / 2f;
        torso.position += new Vector3((0.02f * Mathf.Sin(phase * Mathf.PI * 2f)) - middle.x, hip - middle.y, -middle.z);

        foreach (string side in new[] { ".L", ".R" })
        {
            float u = Mathf.Repeat(phase + (side == ".L" ? 0f : 0.5f), 1f);
            float z, y = 0f, heel;
            if (u < stance)
            {
                float s = u / stance;
                z = half - (2f * half * s);
                heel = 42f * Mathf.SmoothStep(0f, 1f, (s - 0.55f) / 0.45f);
            }
            else
            {
                // Leaves and meets the floor at the floor's own speed.
                float s = (u - stance) / (1f - stance), slope = -2f * half * (1f - stance) / stance;
                float s2 = s * s, s3 = s2 * s;
                z = (((2f * s3) - (3f * s2) + 1f) * -half) + ((s3 - (2f * s2) + s) * slope) + (((-2f * s3) + (3f * s2)) * half) + ((s3 - s2) * slope);
                y = lift * Mathf.Sin(Mathf.PI * s) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, s + 0.15f));
                heel = 42f * (1f - Mathf.SmoothStep(0f, 1f, s / 0.8f));
            }

            Quaternion roll = Quaternion.AngleAxis(heel, Vector3.right);
            var ball = new Vector3(side == ".L" ? -width : width, ground + Mathf.Max(0f, y), z);
            Vector3 ankle = ball + (roll * arch[side]);
            Leg(Bone("thigh" + side), Bone("shin" + side), Bone("foot" + side), ankle, bone1, bone2);
            Bone("foot" + side).rotation = roll * flat["foot" + side];
            Bone("toe" + side).rotation = Quaternion.AngleAxis(u < stance ? 0f : heel * 0.5f, Vector3.right) * flat["toe" + side];
        }
    }

    // Bends the knee forwards so that the ankle lands on the target.
    private static void Leg(Transform thigh, Transform shin, Transform foot, Vector3 ankle, float bone1, float bone2)
    {
        Vector3 line = ankle - thigh.position;
        float distance = Mathf.Min(line.magnitude, (bone1 + bone2) * 0.999f);
        Vector3 direction = line.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(Vector3.forward, direction).normalized;
        float along = ((bone1 * bone1) - (bone2 * bone2) + (distance * distance)) / (2f * distance);
        Vector3 knee = thigh.position + (direction * along) + (bend * Mathf.Sqrt(Mathf.Max(0f, (bone1 * bone1) - (along * along))));
        thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, knee - thigh.position) * thigh.rotation;
        shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, ankle - shin.position) * shin.rotation;
    }

    // It sways to the song, two beats left and right, and nods on each beat.
    private static void Listen(AnimationClip idle, float time)
    {
        Sample(idle, time / 5f * idle.length);
        float beat = Mathf.Sin(time * Mathf.PI * 2f / 2.5f);
        float nod = Mathf.Abs(Mathf.Cos(time * Mathf.PI * 2f / 2.5f));
        Turn("spine", Vector3.forward, beat * 7f);
        Turn("chest", Vector3.forward, beat * 5f);
        Turn("head", Vector3.forward, beat * 11f);
        Turn("head", Vector3.right, (nod * 9f) - 14f);
    }

    // Lifted off the ground, or lying where it was dropped: it kicks and wriggles, its arms are tied. The kit moves the body.
    private static void Dangle(AnimationClip idle, float time)
    {
        Sample(idle, 0f);
        float turn = time / 1.2f * Mathf.PI * 2f;
        Turn("spine", Vector3.right, 6f + (Mathf.Sin(turn * 2f) * 6f));
        Turn("spine", Vector3.forward, Mathf.Sin(turn) * 9f);
        Turn("chest", Vector3.up, Mathf.Cos(turn) * 12f);
        foreach (string side in new[] { ".L", ".R" })
        {
            float half = side == ".L" ? 0f : Mathf.PI;
            float kick = Mathf.Sin((turn * 2f) + half);
            Turn("thigh" + side, Vector3.right, -22f + (kick * 26f));
            Turn("shin" + side, Vector3.right, 38f + (Mathf.Sin((turn * 2f) + half - 1.1f) * 28f));
            Turn("foot" + side, Vector3.right, 25f);
        }

        Turn("head", Vector3.up, Mathf.Sin(turn * 2f) * 16f);
        Turn("head", Vector3.right, -8f);
    }

    // The first part of the source's fall, then its upper body drops back to the floor and it lies still.
    private static void Die(AnimationClip fall, float time)
    {
        const float seated = 0.27f; // where the source sits flat on the floor
        if (_lieBack == 0f)
        {
            // How far it has to lean back from there until its shoulders touch the floor.
            Sample(fall, fall.length * seated);
            float floor = Vertices().Min(v => v.y);
            while (_lieBack < 120f && Vertices("chest", "shoulder").Min(v => v.y) > floor + 0.01f)
            {
                _lieBack += 2f;
                Turn("spine", Vector3.right, -2f);
            }
        }

        Sample(fall, Mathf.Min(time / 0.75f, 1f) * fall.length * seated);
        float tip = Mathf.Clamp01((time - 0.7f) / 0.55f);
        tip *= tip;
        Turn("spine", Vector3.right, -tip * _lieBack);
        Turn("head", Vector3.up, tip * 35f);

        // Whatever is lowest rests on the floor.
        Bone("torso").position += Vector3.down * Vertices().Min(v => v.y) * Mathf.Clamp01(time / 0.4f);
    }

    private static void Turn(string bone, Vector3 axis, float degrees)
    {
        Transform t = Bone(bone);
        t.RotateAround(t.position, axis, degrees);
    }

    private static Transform Bone(string name) => _bones.First(b => b.name == name);

    // The skin in the current pose; with names, only what moves mostly with bones whose names start with one of them.
    private static Vector3[] Vertices(params string[] bones)
    {
        SkinnedMeshRenderer skin = _model.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        Vector3[] points = mesh.vertices.Select(skin.transform.TransformPoint).ToArray();
        UnityEngine.Object.DestroyImmediate(mesh);
        if (bones.Length == 0)
        {
            return points;
        }

        BoneWeight[] weights = skin.sharedMesh.boneWeights;
        return points.Where((_, i) => bones.Any(b => skin.bones[weights[i].boneIndex0].name.StartsWith(b))).ToArray();
    }

    private static string Bake(string name, float length, Action<float> pose)
    {
        int frames = Mathf.CeilToInt(length * FramesPerSecond);
        var keys = _bones.ToDictionary(b => b, _ => new Keyframe[7][].Select(__ => new Keyframe[frames + 1]).ToArray());
        for (int f = 0; f <= frames; f++)
        {
            float time = length * f / frames;
            pose(time);
            foreach (Transform b in _bones)
            {
                Vector3 p = b.localPosition;
                Quaternion q = b.localRotation;
                float[] values = { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                for (int i = 0; i < 7; i++)
                {
                    keys[b][i][f] = new Keyframe(time, values[i]);
                }
            }
        }

        var clip = new AnimationClip { name = name, legacy = true };
        string[] properties =
        {
            "localPosition.x", "localPosition.y", "localPosition.z",
            "localRotation.x", "localRotation.y", "localRotation.z", "localRotation.w",
        };
        foreach (Transform b in _bones.Where(b => b.GetComponent<Renderer>() == null))
        {
            string at = AnimationUtility.CalculateTransformPath(b, _model.transform);
            for (int i = 0; i < 7; i++)
            {
                var curve = new AnimationCurve(keys[b][i]);
                for (int k = 0; k < curve.length; k++)
                {
                    curve.SmoothTangents(k, 0f);
                }

                clip.SetCurve(at, typeof(Transform), properties[i], curve);
            }
        }

        clip.EnsureQuaternionContinuity();
        string asset = $"{_folder}/{name}.anim";
        AssetDatabase.CreateAsset(clip, asset);
        return asset;
    }

    // ---- clothes ---------------------------------------------------------------------------------------------------------

    private static void Dress()
    {
        Material red = Cloth("Knit", new Color(0.50f, 0.07f, 0.07f), 0.30f, true);
        Material fur = Cloth("Fur", new Color(0.78f, 0.75f, 0.68f), 0.35f, false);
        Material green = Cloth("Scarf", new Color(0.10f, 0.27f, 0.15f), 0.30f, true);

        // The skull, measured from the skin: everything that lies along the head bone.
        Transform head = Bone("head");
        Vector3 up = head.up, face = head.forward, side = head.right;
        Vector3[] skull = Vertices().Select(v => v - head.position).Where(v => Vector3.Dot(v, up) > 0.02f && v.magnitude < 0.3f).ToArray();
        float top = skull.Max(v => Vector3.Dot(v, up));
        float brim = top * 0.70f;
        Vector3[] around = skull.Where(v => Vector3.Dot(v, up) > brim - 0.03f).ToArray();
        float front = around.Max(v => Vector3.Dot(v, face)), back = around.Min(v => Vector3.Dot(v, face));
        float left = around.Min(v => Vector3.Dot(v, side)), right = around.Max(v => Vector3.Dot(v, side));
        Vector3 centre = head.position + (up * brim) + (face * (front + back) / 2f) + (side * (left + right) / 2f);
        float radius = Mathf.Max(front - back, right - left) / 2f;

        // The hat rises, then its tip flops over to one side and hangs down.
        var spine = new List<Vector3>();
        var widths = new List<float>();
        Vector3 point = centre, direction = up;
        for (int i = 0; i <= 8; i++)
        {
            spine.Add(point);
            widths.Add(Mathf.Lerp(radius * 1.08f, 0.014f, Mathf.Pow(i / 8f, 0.85f)));
            direction = Quaternion.AngleAxis(i < 2 ? 4f : 21f, (face + (side * -0.6f)).normalized) * direction;
            point += direction * 0.042f;
        }

        Attach("Hat", Tube(spine, widths, 12, side), red, head);
        Attach("Hat bobble", Ball(spine[8] + (direction * 0.02f), 0.036f), fur, head);
        Attach("Hat brim", Ring(centre, up, side, radius * 1.10f, 0.026f), fur, head);

        // The scarf: a thick ring around the neck and one end hanging down the chest.
        Transform neck = Bone("neck"), chest = Bone("chest");
        Vector3 throat = Vector3.Lerp(neck.position, head.position, 0.45f);
        Vector3 along = (Vector3.up + (head.position - neck.position).normalized).normalized;
        Vector3 across = Vector3.Cross(along, chest.forward).normalized;
        Attach("Scarf", Ring(throat, along, across, 0.078f, 0.036f), green, neck);

        // Follows the front of the body, a little in front of the skin.
        Vector3[] skin = Vertices("chest", "spine", "shoulder", "upper_arm", "forearm", "hand");
        var hanging = new List<Vector3>();
        for (int i = 0; i <= 6; i++)
        {
            Vector3 p = throat + (Vector3.down * (0.03f + (i * 0.05f))) + (chest.right * 0.045f);
            float[] near = skin.Where(v => Mathf.Abs(v.y - p.y) < 0.035f && Mathf.Abs(v.x - p.x) < 0.05f).Select(v => v.z).ToArray();
            p.z = i == 0 ? throat.z + 0.10f : near.Length > 0 ? near.Max() + 0.018f : hanging[i - 1].z;
            hanging.Add(p);
        }

        Attach("Scarf end", Strip(hanging, chest.right, 0.042f, 0.010f), green, chest);
    }

    private static Material Cloth(string name, Color colour, float dirt, bool knitted)
    {
        const int size = 64;
        var random = new System.Random(name.Length * 31);
        var image = new Texture2D(size, size, TextureFormat.RGB24, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float shade = 1f - ((float)random.NextDouble() * 0.18f);
                if (knitted)
                {
                    shade *= ((x + (y % 4 < 2 ? 0 : 2)) % 4) < 2 ? 1f : 0.78f;
                }

                shade *= 1f - (dirt * Mathf.PerlinNoise(x * 0.09f, (y * 0.09f) + name.Length));
                image.SetPixel(x, y, new Color(colour.r * shade, colour.g * shade, colour.b * shade));
            }
        }

        string texture = $"{_folder}/{name}.png";
        System.IO.File.WriteAllBytes(texture, image.EncodeToPNG());
        AssetDatabase.ImportAsset(texture);
        var material = new Material(Shader.Find("Standard")) { name = name, mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture) };
        material.SetFloat("_Glossiness", 0f);
        AssetDatabase.CreateAsset(material, $"{_folder}/{name}.mat");
        return material;
    }

    private static void Attach(string name, Mesh mesh, Material material, Transform bone)
    {
        mesh.name = name;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, $"{_folder}/{name}.asset");
        var part = new GameObject(name);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        part.transform.SetParent(bone, true); // the mesh is in world space, the bone carries it from here on
    }

    private static Mesh Tube(List<Vector3> spine, List<float> widths, int sides, Vector3 reference)
    {
        var rings = new List<Vector3[]>();
        for (int i = 0; i < spine.Count; i++)
        {
            Vector3 forward = (spine[Mathf.Min(i + 1, spine.Count - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 a = Vector3.ProjectOnPlane(reference, forward).normalized, b = Vector3.Cross(forward, a);
            rings.Add(Circle(spine[i], a, b, widths[i], sides));
        }

        return Loft(rings, 3f, 3f);
    }

    private static Mesh Ring(Vector3 centre, Vector3 up, Vector3 across, float radius, float thickness)
    {
        across = Vector3.ProjectOnPlane(across, up).normalized;
        Vector3 other = Vector3.Cross(up, across);
        var rings = new List<Vector3[]>();
        for (int i = 0; i <= 14; i++)
        {
            float angle = i % 14 / 14f * Mathf.PI * 2f;
            Vector3 outward = (across * Mathf.Cos(angle)) + (other * Mathf.Sin(angle));
            float uneven = 1f + (0.10f * Mathf.Sin((i % 14) * 2.4f));
            rings.Add(Circle(centre + (outward * radius), outward, up, thickness * uneven, 7));
        }

        return Loft(rings, 1f, 6f);
    }

    private static Mesh Ball(Vector3 centre, float radius)
    {
        var rings = new List<Vector3[]>();
        for (int i = 0; i <= 6; i++)
        {
            float angle = i / 6f * Mathf.PI;
            rings.Add(Circle(centre + (Vector3.down * Mathf.Cos(angle) * radius), Vector3.right, Vector3.back, Mathf.Max(0.0005f, Mathf.Sin(angle) * radius), 8));
        }

        return Loft(rings, 1f, 1f);
    }

    private static Mesh Strip(List<Vector3> path, Vector3 across, float halfWidth, float halfDepth)
    {
        var rings = path.Select(p => new[]
        {
            p - (across * halfWidth) - (Vector3.forward * halfDepth), p + (across * halfWidth) - (Vector3.forward * halfDepth),
            p + (across * halfWidth) + (Vector3.forward * halfDepth), p - (across * halfWidth) + (Vector3.forward * halfDepth),
            p - (across * halfWidth) - (Vector3.forward * halfDepth),
        }).ToList();
        Vector3 tail = path[path.Count - 1];
        rings.Add(Enumerable.Repeat(tail, 5).ToArray());
        return Loft(rings, 2f, 3f);
    }

    private static Vector3[] Circle(Vector3 centre, Vector3 a, Vector3 b, float radius, int sides) =>
        Enumerable.Range(0, sides + 1).Select(i => i % sides / (float)sides * Mathf.PI * 2f)
            .Select(t => centre + (((a * Mathf.Cos(t)) + (b * Mathf.Sin(t))) * radius)).ToArray();

    // Joins the rings with quads; both sides are drawn, so that a hem or a wrong winding never shows a hole.
    private static Mesh Loft(List<Vector3[]> rings, float u, float v)
    {
        int width = rings[0].Length;
        var points = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int face = 0; face < 2; face++)
        {
            int start = points.Count;
            for (int r = 0; r < rings.Count; r++)
            {
                for (int i = 0; i < width; i++)
                {
                    points.Add(rings[r][i]);
                    uvs.Add(new Vector2(u * i / (width - 1), v * r / (rings.Count - 1)));
                }
            }

            for (int r = 0; r + 1 < rings.Count; r++)
            {
                for (int i = 0; i + 1 < width; i++)
                {
                    int a = start + (r * width) + i, b = a + 1, c = a + width, d = c + 1;
                    triangles.AddRange(face == 0 ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                }
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(points);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }
}
