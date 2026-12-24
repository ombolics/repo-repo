using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using DeathReplay.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace DeathReplay.Recording;

/// <summary>
/// A second camera behind the local player. It renders only when asked, into a small texture, and turns the picture into a
/// JPEG without waiting for the graphics card or blocking the game.
/// </summary>
internal sealed class ChaseCamera
{
    private const float BodyCentre = 0.9f;
    private const float Radius = 0.2f;
    private const float HeadRange = 8f;
    private const float RendererRefreshSeconds = 1f;
    private const int JpegQuality = 85;
    private const int AntiAliasing = 4;

    // The levels are black beyond a few metres; the clip should show more of the surroundings than the player saw.
    private const float FogFactor = 2f;
    private const float FillPerBrightness = 0.12f;

    private readonly ConcurrentBag<byte[]> _buffers = new();
    private readonly List<Renderer> _body = new();
    private readonly List<Renderer> _shown = new();
    private readonly int _walls = LayerMask.GetMask("Default", "StaticGrabObject");

    private Camera? _camera;
    private Light? _fill;
    private byte[] _curve = BrightnessCurve.Create(1f);
    private float _curveBrightness = 1f;
    private Vector3 _anchor;
    private Vector3 _forward = Vector3.forward;
    private float _refreshIn;
    private int _bufferSize;
    private double _renderSeconds;
    private int _renders;

    /// <summary>Average time the game waited for one picture, in milliseconds. The graphics card's own work is not in it.</summary>
    public double AverageMilliseconds => _renders == 0 ? 0 : _renderSeconds * 1000 / _renders;

    /// <summary>Takes a picture. After the death the camera stays where it was and only turns towards the head.</summary>
    public Picture? Capture(PlayerAvatar player, bool dead, int height, float deltaTime)
    {
        Camera? main = Camera.main;
        PlayerAvatarVisuals? visuals = player.playerAvatarVisuals;
        if (!main || !visuals || !visuals!.animBotRoot)
        {
            return null;
        }

        bool fresh = !_camera;
        Camera camera = fresh ? Create(main!) : _camera!;
        if (dead && !fresh)
        {
            LookAtRemains(player, camera.transform, deltaTime);
        }
        else
        {
            Follow(visuals.animBotRoot.transform, main!.transform, camera.transform, fresh ? 1f : deltaTime * 10f);
        }

        RefreshBody(visuals, deltaTime);
        var watch = Stopwatch.StartNew();
        camera.farClipPlane = main!.farClipPlane * FogFactor;
        Picture picture = Render(camera, height);
        _renderSeconds += watch.Elapsed.TotalSeconds;
        _renders++;
        return picture;
    }

    public void Release()
    {
        if (_camera)
        {
            UnityEngine.Object.Destroy(_camera!.gameObject);
        }

        _camera = null;
        _fill = null;
        _body.Clear();
        _refreshIn = 0f;
        _renderSeconds = 0;
        _renders = 0;
    }

    private Camera Create(Camera main)
    {
        // Lives in the level's scene, so it goes away with it.
        _camera = new GameObject("DeathReplay Camera").AddComponent<Camera>();
        _camera.CopyFrom(main);
        _camera.enabled = false; // rendered by hand
        _camera.targetTexture = null;
        _camera.rect = new Rect(0f, 0f, 1f, 1f);
        _camera.fieldOfView = 75f;
        _camera.nearClipPlane = 0.05f;
        _camera.cullingMask = main.cullingMask | LayerMask.GetMask("PlayerVisualsLocal");

        // Switched on only while our picture is drawn, so the player never sees it.
        _fill = _camera.gameObject.AddComponent<Light>();
        _fill.type = LightType.Point;
        _fill.range = 14f;
        _fill.color = new Color(1f, 0.97f, 0.9f);
        _fill.shadows = LightShadows.None;
        _fill.enabled = false;
        return _camera;
    }

    private void Follow(Transform body, Transform view, Transform camera, float blend)
    {
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
        if (forward.sqrMagnitude > 0.01f)
        {
            _forward = Vector3.Slerp(_forward, forward.normalized, blend);
        }

        _anchor = body.position + (Vector3.up * BodyCentre);
        Vector3 offset = (Vector3.up * Plugin.Settings.CameraHeight.Value) - (_forward * Plugin.Settings.CameraDistance.Value);
        float free = Physics.SphereCast(_anchor, Radius, offset.normalized, out RaycastHit hit, offset.magnitude, _walls, QueryTriggerInteraction.Ignore)
            ? hit.distance
            : offset.magnitude;
        camera.position = _anchor + (offset.normalized * free);
        camera.rotation = Quaternion.LookRotation(_anchor + (_forward * 1.5f) - camera.position);
    }

    private void LookAtRemains(PlayerAvatar player, Transform camera, float deltaTime)
    {
        Component? head = GameFields.HeadOf(player);

        // The head waits somewhere else until the game drops it at the body.
        Vector3 target = head && Vector3.Distance(head!.transform.position, _anchor) < HeadRange ? head.transform.position : _anchor;
        Vector3 direction = target - camera.position;
        if (direction.sqrMagnitude > 0.01f)
        {
            camera.rotation = Quaternion.Slerp(camera.rotation, Quaternion.LookRotation(direction), deltaTime * 6f);
        }
    }

    private void RefreshBody(PlayerAvatarVisuals visuals, float deltaTime)
    {
        _refreshIn -= deltaTime;
        if (_refreshIn > 0f)
        {
            return;
        }

        _refreshIn = RendererRefreshSeconds;
        _body.Clear();
        _body.AddRange(visuals.animBotRoot.GetComponentsInChildren<Renderer>(true));
        Transform? claw = GameFields.ClawOf(visuals);
        if (claw)
        {
            _body.AddRange(claw!.GetComponentsInChildren<Renderer>(true));
        }
    }

    private Picture Render(Camera camera, int height)
    {
        int width = height * 16 / 9;
        RenderTexture smooth = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, AntiAliasing);
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        float extra = (Plugin.Settings.Brightness.Value - 1f) * FillPerBrightness;
        Color ambient = RenderSettings.ambientLight;
        float fogStart = RenderSettings.fogStartDistance;
        float fogEnd = RenderSettings.fogEndDistance;

        // The game draws the local player's body as a shadow only. Show it for this one picture.
        _shown.Clear();
        try
        {
            foreach (Renderer renderer in _body)
            {
                if (renderer && renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    _shown.Add(renderer);
                }
            }

            RenderSettings.ambientLight = ambient + new Color(extra, extra, extra, 0f);
            RenderSettings.fogStartDistance = fogStart * FogFactor;
            RenderSettings.fogEndDistance = fogEnd * FogFactor;
            if (_fill)
            {
                _fill!.intensity = extra * 5f;
                _fill.enabled = extra > 0f;
            }

            camera.targetTexture = smooth;
            camera.Render();
            Graphics.Blit(smooth, target);
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(smooth);
            RenderSettings.ambientLight = ambient;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            if (_fill)
            {
                _fill!.enabled = false;
            }

            foreach (Renderer renderer in _shown)
            {
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        var picture = new Picture();
        AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, request =>
        {
            RenderTexture.ReleaseTemporary(target);
            if (!request.hasError)
            {
                Encode(request, picture, width, height);
            }
        });
        return picture;
    }

    private void Encode(AsyncGPUReadbackRequest request, Picture picture, int width, int height)
    {
        var data = request.GetData<byte>();
        if (_bufferSize != data.Length)
        {
            _bufferSize = data.Length;
            _buffers.Clear();
        }

        if (!_buffers.TryTake(out byte[] pixels) || pixels.Length != data.Length)
        {
            pixels = new byte[data.Length];
        }

        data.CopyTo(pixels);
        byte[] curve = Curve();
        Task.Run(() =>
        {
            try
            {
                BrightnessCurve.Apply(curve, pixels, pixels.Length);
                picture.Jpeg = ImageConversion.EncodeArrayToJPG(
                    pixels, GraphicsFormat.R8G8B8A8_SRGB, (uint)width, (uint)height, 0, JpegQuality);
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug($"A picture could not be saved: {e.Message}");
            }

            _buffers.Add(pixels);
        });
    }

    private byte[] Curve()
    {
        float brightness = Plugin.Settings.Brightness.Value;
        if (!Mathf.Approximately(brightness, _curveBrightness))
        {
            _curveBrightness = brightness;
            _curve = BrightnessCurve.Create(brightness);
        }

        return _curve;
    }
}
