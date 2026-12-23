// Copy this file into a Unity project as Assets/Editor/BuildTestMonsterBundle.cs (it must be under a folder named "Editor").
// Use the same Unity version as the game (6000.3.28) and the "3D (Built-in Render Pipeline)" template: the game has no URP.
//
// In the editor: select the .glb assets (or prefabs) in the Project window, then menu REPO > Build TestMonster bundle from selection.
// From the command line (everything under Assets/Models, no GUI):
//   Unity.exe -batchmode -quit -projectPath <project> -logFile <log> -executeMethod BuildTestMonsterBundle.BuildFromModelsFolder
// Either way the bundle lands in <project>/AssetBundles/testmonster; copy that file into the model folder monsters/testmonster of the plugin.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BuildTestMonsterBundle
{
    private const string BundleName = "testmonster";
    private const string ModelsFolder = "Assets/Models";

    [MenuItem("REPO/Build TestMonster bundle from selection")]
    private static void BuildFromSelection()
    {
        string[] paths = Selection.GetFiltered<UnityEngine.Object>(SelectionMode.Assets)
            .Select(AssetDatabase.GetAssetPath)
            .Where(p => !string.IsNullOrEmpty(p) && !AssetDatabase.IsValidFolder(p))
            .ToArray();

        if (paths.Length == 0)
        {
            EditorUtility.DisplayDialog("TestMonster", "Select one or more .glb assets or prefabs in the Project window first.", "OK");
            return;
        }

        EditorUtility.RevealInFinder(Build(paths));
    }

    public static void BuildFromModelsFolder()
    {
        try
        {
            string[] paths = AssetDatabase.FindAssets(string.Empty, new[] { ModelsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !AssetDatabase.IsValidFolder(p) && IsModel(p))
                .Distinct()
                .ToArray();

            if (paths.Length == 0)
            {
                throw new InvalidOperationException($"No models found under {ModelsFolder}.");
            }

            Build(paths);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError($"TestMonster: bundle build failed: {e}");
            EditorApplication.Exit(1);
        }
    }

    private static bool IsModel(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext == ".glb" || ext == ".gltf" || ext == ".fbx" || ext == ".prefab";
    }

    private static string Build(string[] paths)
    {
        // Start clean so a previous selection does not leak into this bundle.
        foreach (string old in AssetDatabase.GetAssetPathsFromAssetBundle(BundleName))
        {
            AssetImporter.GetAtPath(old).assetBundleName = string.Empty;
        }

        foreach (string path in paths)
        {
            Report(path);
            AssetImporter.GetAtPath(path).assetBundleName = BundleName;
        }

        string outDir = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "AssetBundles");
        Directory.CreateDirectory(outDir);

        BuildPipeline.BuildAssetBundles(outDir, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);

        string result = Path.Combine(outDir, BundleName);
        Debug.Log($"TestMonster: bundled {paths.Length} asset(s) into {result}");
        return result;
    }

    // What the game plugin will care about, checked here so a problem shows up before the bundle is copied anywhere:
    // shaders that did not import (pink in game) and whether the clips are legacy (the plugin plays them via Animation).
    private static void Report(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null)
        {
            Debug.LogWarning($"TestMonster: {path} has no GameObject main asset.");
            return;
        }

        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        int vertices = renderers.OfType<SkinnedMeshRenderer>().Sum(r => r.sharedMesh != null ? r.sharedMesh.vertexCount : 0);
        string shaders = string.Join(", ", renderers.SelectMany(r => r.sharedMaterials)
            .Where(m => m != null)
            .Select(m => m.shader == null ? "<missing shader>" : $"{m.shader.name} (supported: {m.shader.isSupported})")
            .Distinct());

        AnimationClip[] clips = AnimationUtility.GetAnimationClips(go);
        var sb = new StringBuilder($"TestMonster: {path}: {renderers.Length} renderers, {vertices} vertices. ");
        sb.Append($"Shaders: {shaders}. ");
        sb.Append($"Animation component: {go.GetComponentInChildren<Animation>() != null}, Animator: {go.GetComponentInChildren<Animator>() != null}. ");
        sb.Append($"Clips: {clips.Length} (legacy: {clips.Count(c => c.legacy)}) [{string.Join(", ", clips.Select(c => c.name))}]");
        Debug.Log(sb.ToString());
    }
}
