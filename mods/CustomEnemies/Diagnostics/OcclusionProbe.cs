using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using MonsterKit;
using UnityEngine;

namespace CustomEnemies.Diagnostics;

/// <summary>
/// Diagnostics for "why is the spawned model partly covered by a dark shape near doors?". The game's own code has no
/// culling that touches foreign renderers (see docs/game/rooms-fog-and-culling.md), so what is left are rendering-level
/// causes. Each key tries one suspect in the running game and logs what it found:
/// <list type="bullet">
/// <item><b>Census</b>: layer, shader, render queue of the game's own renderers near the camera, camera and fog settings, and
/// the same facts about our model, to compare how the game renders its own things.</item>
/// <item><b>Occlusion flag</b>: switches <c>allowOcclusionWhenDynamic</c> off on the model's renderers (Unity's baked
/// occlusion culling may hide dynamic objects behind occluders such as doors).</item>
/// <item><b>Game shader</b>: replaces the model's materials with the shader most of the nearby world uses (same texture), and back.</item>
/// <item><b>Layer</b>: moves the model to the next Unity layer, in case something is drawn over layer 0.</item>
/// </list>
/// </summary>
internal sealed class OcclusionProbe : MonoBehaviour
{
    private ConfigEntry<KeyCode> _censusKey = null!;
    private ConfigEntry<KeyCode> _occlusionKey = null!;
    private ConfigEntry<KeyCode> _gameShaderKey = null!;
    private ConfigEntry<KeyCode> _layerKey = null!;

    private Func<GameObject?> _getModel = () => null;

    // State that belongs to one spawned model; reset when a new one appears.
    private GameObject? _tracked;
    private Material[][]? _originalMaterials;
    private bool _occlusionOff;

    public void Initialize(ConfigFile file, Func<GameObject?> getModel)
    {
        _getModel = getModel;
        _censusKey = file.Bind("Diagnostics", "CensusKey", KeyCode.F9,
            "Logs layer, shader and render queue of the game's renderers near the camera, plus camera, fog and model details.");
        _occlusionKey = file.Bind("Diagnostics", "OcclusionKey", KeyCode.F6,
            "Toggles allowOcclusionWhenDynamic on the model's renderers (off = never hidden by baked occlusion culling).");
        _gameShaderKey = file.Bind("Diagnostics", "GameShaderKey", KeyCode.F5,
            "Swaps the model's materials for ones using the shader most of the nearby world uses, and back.");
        _layerKey = file.Bind("Diagnostics", "NextLayerKey", KeyCode.F12,
            "Moves the model to the next named Unity layer and logs it.");
    }

    private void Update()
    {
        try
        {
            if (Hotkey.WasPressedThisFrame(_censusKey.Value))
            {
                Census();
            }
            else if (Hotkey.WasPressedThisFrame(_occlusionKey.Value))
            {
                ToggleOcclusion();
            }
            else if (Hotkey.WasPressedThisFrame(_gameShaderKey.Value))
            {
                ToggleGameShader();
            }
            else if (Hotkey.WasPressedThisFrame(_layerKey.Value))
            {
                NextLayer();
            }
        }
        catch (Exception e)
        {
            // Only reachable on a key press, so logging every time cannot spam the log.
            Plugin.Log.LogError($"OcclusionProbe failed: {e}");
        }
    }

    // The model that is currently spawned, or null. Resets the per-model state when it is a different one than last time.
    private GameObject? Model()
    {
        GameObject? model = _getModel();
        if (model == null)
        {
            Plugin.Log.LogInfo("Probe: no model spawned yet (spawn it first).");
            return null;
        }

        if (model != _tracked)
        {
            _tracked = model;
            _originalMaterials = null;
            _occlusionOff = false;
        }

        return model;
    }

    private void Census()
    {
        Camera? cam = Camera.main;
        if (cam == null)
        {
            Plugin.Log.LogInfo("Probe: no main camera (join a level first).");
            return;
        }

        GameObject? model = _getModel();
        var sb = new StringBuilder("Probe census. ");
        sb.Append($"Camera: cullingMask={cam.cullingMask}, useOcclusionCulling={cam.useOcclusionCulling}, ")
          .Append($"depthTextureMode={cam.depthTextureMode}, renderingPath={cam.actualRenderingPath}, allowHDR={cam.allowHDR}. ");
        sb.Append($"Fog: on={RenderSettings.fog}, mode={RenderSettings.fogMode}, start={RenderSettings.fogStartDistance:F1}, ")
          .Append($"end={RenderSettings.fogEndDistance:F1}, colour={RenderSettings.fogColor}.");
        Plugin.Log.LogInfo(sb.ToString());

        if (model != null)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Plugin.Log.LogInfo($"Probe model renderer '{r.name}': layer={LayerName(r.gameObject)}, " +
                                   $"allowOcclusionWhenDynamic={r.allowOcclusionWhenDynamic}, shadows={r.shadowCastingMode}, " +
                                   $"bounds size={r.bounds.size.ToString("F2")}, " +
                                   $"materials=[{string.Join("; ", r.sharedMaterials.Where(m => m != null).Select(Describe))}]");
            }
        }

        Vector3 origin = cam.transform.position;
        IEnumerable<Renderer> near = FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy
                        && (model == null || !r.transform.IsChildOf(model.transform))
                        && (r.bounds.center - origin).sqrMagnitude < 15f * 15f);

        var groups = near
            .GroupBy(r => (Layer: LayerName(r.gameObject), Shader: ShaderName(r.sharedMaterial), Queue: r.sharedMaterial != null ? r.sharedMaterial.renderQueue : -1))
            .OrderByDescending(g => g.Count())
            .Take(14)
            .ToList();

        Plugin.Log.LogInfo($"Probe: the game's renderers within 15 m, grouped (top {groups.Count}):");
        foreach (var g in groups)
        {
            Plugin.Log.LogInfo($"  {g.Count(),4} x layer '{g.Key.Layer}', shader '{g.Key.Shader}', queue {g.Key.Queue}");
        }
    }

    private void ToggleOcclusion()
    {
        GameObject? model = Model();
        if (model == null)
        {
            return;
        }

        _occlusionOff = !_occlusionOff;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            r.allowOcclusionWhenDynamic = !_occlusionOff;
        }

        Plugin.Log.LogInfo($"Probe: allowOcclusionWhenDynamic is now {(!_occlusionOff).ToString().ToLowerInvariant()} on the model " +
                           $"({(_occlusionOff ? "baked occlusion can no longer hide it" : "back to the default")}).");
    }

    private void ToggleGameShader()
    {
        GameObject? model = Model();
        Camera? cam = Camera.main;
        if (model == null || cam == null)
        {
            return;
        }

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);

        if (_originalMaterials != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterials = _originalMaterials[i];
            }

            _originalMaterials = null;
            Plugin.Log.LogInfo("Probe: the model's own materials are back.");
            return;
        }

        Shader? shader = MostCommonNearbyShader(cam.transform.position, model);
        if (shader == null)
        {
            Plugin.Log.LogWarning("Probe: found no suitable opaque shader among the game's nearby renderers.");
            return;
        }

        _originalMaterials = renderers.Select(r => r.sharedMaterials).ToArray();
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterials = _originalMaterials[i].Select(m => WithGameShader(m, shader)).ToArray();
        }

        Plugin.Log.LogInfo($"Probe: the model now uses the game's shader '{shader.name}' (same texture).");
    }

    private void NextLayer()
    {
        GameObject? model = Model();
        if (model == null)
        {
            return;
        }

        int layer = model.layer;
        for (int step = 0; step < 32; step++)
        {
            layer = (layer + 1) % 32;
            if (LayerMask.LayerToName(layer).Length > 0)
            {
                break;
            }
        }

        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = layer;
        }

        Plugin.Log.LogInfo($"Probe: the model is now on layer {layer} '{LayerMask.LayerToName(layer)}'.");
    }

    // Opaque, ordinary geometry shaders only: not UI, particles, hidden helper shaders or anything in the transparent queue.
    private static Shader? MostCommonNearbyShader(Vector3 origin, GameObject model)
    {
        return FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && !r.transform.IsChildOf(model.transform)
                        && (r.bounds.center - origin).sqrMagnitude < 15f * 15f)
            .Select(r => r.sharedMaterial)
            .Where(m => m != null && m.shader != null && m.renderQueue < 2500
                        && !m.shader.name.StartsWith("Hidden/", StringComparison.Ordinal)
                        && !m.shader.name.Contains("UI") && !m.shader.name.Contains("Particle")
                        && m.HasProperty("_MainTex"))
            .GroupBy(m => m.shader)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault();
    }

    private static Material WithGameShader(Material original, Shader shader)
    {
        var copy = new Material(shader);
        Texture? tex = original.HasProperty("baseColorTexture") ? original.GetTexture("baseColorTexture") : original.mainTexture;
        if (tex != null)
        {
            copy.mainTexture = tex;
            if (copy.HasProperty("_BaseMap"))
            {
                copy.SetTexture("_BaseMap", tex);
            }
        }

        return copy;
    }

    private static string LayerName(GameObject go) => LayerMask.LayerToName(go.layer) is { Length: > 0 } name ? name : go.layer.ToString();

    private static string ShaderName(Material? m) => m != null && m.shader != null ? m.shader.name : "<none>";

    private static string Describe(Material m) =>
        $"{ShaderName(m)} (queue {m.renderQueue}, keywords [{string.Join(",", m.shaderKeywords)}])";
}
