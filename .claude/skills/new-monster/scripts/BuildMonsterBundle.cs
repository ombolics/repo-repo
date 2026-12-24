// Copied into the bundle project by monster.py (Assets/Editor); not part of any mod.
//   Unity.exe -batchmode -quit -projectPath <project> -logFile <log> -executeMethod BuildMonsterBundle.Run
//             -monsterModel Assets/Monsters/<name>/<name>.glb -monsterBundle <name> -monsterReport <file.json>
// With a script given to --prepare, its PrepareMonster.Run(model path) makes the assets to bundle: a prefab, then its clips.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BuildMonsterBundle
{
    [Serializable]
    private class ClipReport
    {
        public string name;
        public float length;
        public bool legacy;

        // How far the body's centre moves between the first and the last frame, sideways. An in-place walk gives about 0.
        public float drift;
    }

    [Serializable]
    private class Report
    {
        public string unity;
        public int renderers;
        public int vertices;
        public Vector3 size;
        public float feet;
        public string pose;
        public string[] shaders;
        public string[] problems;
        public ClipReport[] clips;
        public string bundle;
    }

    public static void Run()
    {
        try
        {
            string model = Argument("-monsterModel");
            string bundle = Argument("-monsterBundle");
            UseLegacyAnimations(model);
            Type prepare = Type.GetType("PrepareMonster");
            string[] assets = prepare == null
                ? new[] { model }
                : (string[])prepare.GetMethod("Run").Invoke(null, new object[] { model });
            AssetDatabase.SaveAssets();
            Report report = Inspect(assets);

            string outDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "AssetBundles");
            Directory.CreateDirectory(outDir);
            var build = new AssetBundleBuild { assetBundleName = bundle, assetNames = assets };
            if (BuildPipeline.BuildAssetBundles(outDir, new[] { build }, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64) == null)
            {
                throw new InvalidOperationException("BuildAssetBundles returned nothing; see the errors above.");
            }

            report.bundle = Path.Combine(outDir, bundle);
            File.WriteAllText(Argument("-monsterReport"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError($"BuildMonsterBundle failed: {e}");
            EditorApplication.Exit(1);
        }
    }

    private static string Argument(string name)
    {
        string[] all = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(all, name);
        return at >= 0 && at + 1 < all.Length ? all[at + 1] : throw new ArgumentException($"Missing {name}.");
    }

    // The plugin plays legacy clips. glTFast imports Mecanim clips unless told otherwise.
    private static void UseLegacyAnimations(string path)
    {
        AssetImporter importer = AssetImporter.GetAtPath(path);
        if (importer == null)
        {
            throw new FileNotFoundException($"Unity did not import {path}.");
        }

        if (importer is ModelImporter fbx)
        {
            fbx.animationType = ModelImporterAnimationType.Legacy;
            fbx.importAnimation = true;
        }
        else
        {
            var settings = new SerializedObject(importer);
            SerializedProperty method = settings.FindProperty("importSettings.animationMethod");
            if (method == null)
            {
                throw new InvalidOperationException($"{importer.GetType().Name} has no animation setting: glTFast changed or is missing.");
            }

            method.enumValueIndex = Array.IndexOf(method.enumNames, "Legacy");
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        importer.SaveAndReimport();
    }

    private static Report Inspect(string[] assets)
    {
        string path = assets[0];
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            throw new InvalidOperationException($"{path} contains no model.");
        }

        AnimationClip[] clips = assets.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        GameObject model = UnityEngine.Object.Instantiate(asset);
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        var problems = new List<string>();
        if (renderers.Length == 0)
        {
            problems.Add("The model has no renderer: nothing would be visible.");
        }

        if (clips.Any(c => !c.legacy))
        {
            problems.Add("Some clips are not legacy.");
        }

        // The size in the idle pose, not the bind pose: arms spread out in a T-pose would make it look too wide.
        AnimationClip idle = clips.FirstOrDefault(c => c.length > 0.05f && c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0);
        Pose(model, idle, 0f);
        Bounds body = Measure(renderers);

        var report = new Report
        {
            unity = Application.unityVersion,
            renderers = renderers.Length,
            vertices = renderers.Sum(r => r is SkinnedMeshRenderer s
                ? (s.sharedMesh != null ? s.sharedMesh.vertexCount : 0)
                : r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null ? f.sharedMesh.vertexCount : 0),
            size = body.size,
            feet = body.min.y,
            pose = idle != null ? idle.name : "bind pose",
            shaders = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.shader.name).Distinct().ToArray(),
            clips = clips.Select(c => new ClipReport { name = c.name, length = c.length, legacy = c.legacy, drift = Drift(model, renderers, c) }).ToArray(),
            problems = problems.ToArray(),
        };
        UnityEngine.Object.DestroyImmediate(model);
        return report;
    }

    private static void Pose(GameObject model, AnimationClip clip, float time)
    {
        if (clip != null)
        {
            clip.SampleAnimation(model, time);
        }
    }

    private static float Drift(GameObject model, Renderer[] renderers, AnimationClip clip)
    {
        if (!clip.legacy || clip.length < 0.05f)
        {
            return 0f;
        }

        Pose(model, clip, 0f);
        Vector3 start = Measure(renderers).center;
        Pose(model, clip, clip.length * 0.999f); // exactly at the end a looping clip is back at its first frame
        return Vector3.ProjectOnPlane(Measure(renderers).center - start, Vector3.up).magnitude;
    }

    private static Bounds Measure(Renderer[] renderers)
    {
        Bounds? all = null;
        foreach (Renderer renderer in renderers)
        {
            Bounds one = renderer.bounds;
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
            {
                // renderer.bounds of a skinned mesh is a guess that ignores the pose.
                var baked = new Mesh();
                skinned.BakeMesh(baked, true);
                Vector3[] points = baked.vertices;
                if (points.Length > 0)
                {
                    one = new Bounds(skinned.transform.TransformPoint(points[0]), Vector3.zero);
                    foreach (Vector3 point in points)
                    {
                        one.Encapsulate(skinned.transform.TransformPoint(point));
                    }
                }

                UnityEngine.Object.DestroyImmediate(baked);
            }

            if (all.HasValue)
            {
                Bounds sum = all.Value;
                sum.Encapsulate(one);
                all = sum;
            }
            else
            {
                all = one;
            }
        }

        return all ?? default;
    }
}
