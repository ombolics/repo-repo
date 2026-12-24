using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Loads the model and spawns it: on a key press, for the automatic spawns of <see cref="MonsterLifecycle"/>, and as the copy
/// of the host's monster on the other players' machines (<see cref="MonsterPuppet"/>). It answers three questions:
/// does the model show up at a sane size, do its materials render (not pink), do its animations play. With the AI switched on
/// (default) the spawned model also gets a <see cref="MonsterController"/> and behaves like a monster; with it off, the
/// next-clip key cycles through the animations by hand.
/// </summary>
internal sealed class MonsterRunner : MonoBehaviour
{
    private MonsterContext _monster = null!;
    private AssetBundle? _bundle;
    private GameObject? _prefab;
    private GameObject? _instance;
    private AnimationClip[] _clips = Array.Empty<AnimationClip>();
    private int _clipIndex;

    // Manual clip cycling (AI off). The monster controller has its own player.
    private ClipPlayer? _manualPlayer;

    private SoundLibrary _sounds = null!;

    public void Initialize(MonsterContext monster)
    {
        _monster = monster;
        _sounds = new SoundLibrary(monster.Log);
    }

    private void Start()
    {
        // Sound files load in the background so that the first spawn does not wait for them.
        StartCoroutine(_sounds.Load(Path.Combine(_monster.Directory, _monster.Config.SoundFolder.Value)));
    }

    /// <summary>The model that is currently spawned, or null. Read by <see cref="MonsterLifecycle"/>.</summary>
    internal GameObject? Instance => _instance;

    /// <summary>Set if this monster is one of the game's enemies; then the game creates it, not this class.</summary>
    internal GameEnemyKind? Kind { get; set; }

    internal AnimationClip[] Clips => _clips;

    internal SoundLibrary Sounds => _sounds;

    private void Update()
    {
        if (!_monster.Config.Enabled.Value)
        {
            return;
        }

        try
        {
            if (Hotkey.WasPressedThisFrame(_monster.Config.SpawnKey.Value))
            {
                Spawn();
            }
            else if (Hotkey.WasPressedThisFrame(_monster.Config.NextClipKey.Value))
            {
                NextClip();
            }

            Kind?.Tick();
            _manualPlayer?.Tick(Time.deltaTime);
        }
        catch (Exception e)
        {
            // Only reachable on a key press or while a clip plays; drop the player so a failing clip does not repeat every frame.
            _monster.Log.LogError($"Spawning failed: {e}");
            _manualPlayer?.Stop();
            _manualPlayer = null;
        }
    }

    private void Spawn()
    {
        if (_monster.Config.AiEnabled.Value && MonsterNetwork.InMultiplayer && !SemiFunc.IsMasterClientOrSingleplayer())
        {
            _monster.Log.LogWarning("Only the host can spawn the monster: it is the host's machine that thinks for it.");
            return;
        }

        if (!EnsurePrefab())
        {
            return;
        }

        Camera? cam = Camera.main;
        if (PlayerAvatar.instance == null || cam == null)
        {
            _monster.Log.LogWarning("Not in a level (no player or camera yet). Join a level and press the key again.");
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;

        // Drop the model onto the floor in front of the player; fall back to the player's own height if nothing is hit.
        Vector3 spot = cam.transform.position + (forward * _monster.Config.Distance.Value);
        spot = Physics.Raycast(spot, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point
            : new Vector3(spot.x, PlayerAvatar.instance.transform.position.y, spot.z);

        Quaternion rotation = Quaternion.LookRotation(-forward) * Quaternion.Euler(0f, _monster.Config.YawOffset.Value, 0f);

        if (_monster.Config.AiEnabled.Value)
        {
            if (Kind != null)
            {
                Kind.Summon(spot, Quaternion.LookRotation(-forward));
                return;
            }

            SpawnMonster(spot, rotation);
            return;
        }

        GameObject instance = Place(spot, rotation);
        _clipIndex = 0;
        if (_clips.Length > 0)
        {
            _manualPlayer = new ClipPlayer(instance);
            Play(_clips[0]);
        }
    }

    /// <summary>Spawns the thinking monster (singleplayer or host). Null if the model could not be loaded.</summary>
    internal MonsterController? SpawnMonster(Vector3 position, Quaternion rotation)
    {
        if (!EnsurePrefab())
        {
            return null;
        }

        MonsterController monster = Place(position, rotation).AddComponent<MonsterController>();
        monster.Initialize(monster.gameObject, _clips, _monster, _sounds, null);
        return monster;
    }

    /// <summary>Spawns the copy of the host's monster. Null if the model could not be loaded.</summary>
    internal MonsterPuppet? SpawnPuppet(Vector3 position, Quaternion rotation)
    {
        if (!EnsurePrefab())
        {
            return null;
        }

        MonsterPuppet puppet = Place(position, rotation).AddComponent<MonsterPuppet>();
        puppet.Initialize(_clips, _monster, _sounds, null);
        return puppet;
    }

    // Replaces whatever model is there.
    private GameObject Place(Vector3 position, Quaternion rotation)
    {
        _manualPlayer?.Stop();
        _manualPlayer = null;
        if (_instance != null)
        {
            Destroy(_instance);
        }

        return CreateModel(position, rotation, null);
    }

    /// <summary>The bare model. <see cref="EnsurePrefab"/> must have succeeded.</summary>
    internal GameObject CreateModel(Vector3 position, Quaternion rotation, Transform? parent)
    {
        GameObject instance = Instantiate(_prefab!, position, rotation, parent);
        _instance = instance;
        instance.transform.localScale = _prefab!.transform.localScale * _monster.Config.Scale.Value;

        if (_monster.Config.UseStandardShader.Value)
        {
            ModelMaterials.UseStandardShader(instance);
        }

        Report(instance);
        return instance;
    }

    internal bool EnsurePrefab()
    {
        if (_prefab != null)
        {
            return true;
        }

        string path = Path.Combine(_monster.Directory, _monster.Config.BundleFile.Value);
        if (!File.Exists(path))
        {
            _monster.Log.LogError($"Bundle not found: {path}. Build it from the model first (the bundle command of the new-monster skill).");
            return false;
        }

        _bundle = AssetBundle.LoadFromFile(path);
        if (_bundle == null)
        {
            _monster.Log.LogError($"Could not load the bundle ({path}). Wrong Unity version or build target, or it is already loaded.");
            return false;
        }

        GameObject[] all = _bundle.LoadAllAssets<GameObject>().OrderBy(o => o.name, StringComparer.Ordinal).ToArray();
        _monster.Log.LogInfo($"Bundle has {all.Length} GameObject asset(s): {string.Join(", ", all.Select(o => o.name))}");

        // Clips are sub-assets of the model; the editor's "__preview__" clips are not real animations.
        _clips = _bundle.LoadAllAssets<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
            .OrderBy(c => c.name, StringComparer.Ordinal)
            .ToArray();
        _monster.Log.LogInfo($"Bundle has {_clips.Length} animation clip(s), {_clips.Count(c => c.legacy)} legacy: " +
                           $"[{string.Join(", ", _clips.Select(c => c.name))}]");

        string wanted = _monster.Config.PrefabName.Value;
        _prefab = wanted.Length == 0 ? all.FirstOrDefault() : all.FirstOrDefault(o => o.name == wanted);
        if (_prefab == null)
        {
            _monster.Log.LogError(wanted.Length == 0
                ? "The bundle contains no GameObject asset."
                : $"No GameObject named '{wanted}' in the bundle (see the list above).");
        }

        return _prefab != null;
    }

    // What to look at to judge the import: size, vertex budget, bones, shaders that did not survive (rendered pink).
    private void Report(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        int vertices = 0;
        int bones = 0;
        Bounds? bounds = null;
        var shaders = new System.Collections.Generic.HashSet<string>();
        var unsupported = new System.Collections.Generic.HashSet<string>();

        foreach (Renderer r in renderers)
        {
            bounds = bounds.HasValue ? Encapsulate(bounds.Value, r.bounds) : r.bounds;

            if (r is SkinnedMeshRenderer skinned)
            {
                bones += skinned.bones.Length;
                vertices += skinned.sharedMesh != null ? skinned.sharedMesh.vertexCount : 0;
            }
            else if (r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
            {
                vertices += filter.sharedMesh.vertexCount;
            }

            foreach (Material material in r.sharedMaterials.Where(m => m != null))
            {
                shaders.Add(material.shader.name);
                if (!material.shader.isSupported)
                {
                    unsupported.Add(material.shader.name);
                }
            }
        }

        var sb = new StringBuilder("Spawned '").Append(instance.name).Append("': ");
        sb.Append(renderers.Length).Append(" renderers, ").Append(vertices).Append(" vertices, ").Append(bones).Append(" bones");
        if (bounds.HasValue)
        {
            sb.Append(", size ").Append(bounds.Value.size.ToString("F2")).Append(" m (a Semibot is about 1.7 m tall)");
        }

        sb.Append(". Shaders: ").Append(string.Join(", ", shaders));
        sb.Append(". Components on the root: ").Append(string.Join(", ", instance.GetComponents<Component>().Select(c => c.GetType().Name)));
        _monster.Log.LogInfo(sb.ToString());

        if (unsupported.Count > 0)
        {
            _monster.Log.LogWarning($"Shaders not supported in this game (the model will look pink): {string.Join(", ", unsupported)}");
        }
    }

    private static Bounds Encapsulate(Bounds a, Bounds b)
    {
        a.Encapsulate(b);
        return a;
    }

    private void NextClip()
    {
        if (_instance == null || _clips.Length == 0)
        {
            _monster.Log.LogInfo("Nothing to cycle through (spawn the model first, and make sure the bundle has animation clips).");
            return;
        }

        if (_manualPlayer == null)
        {
            _monster.Log.LogInfo("Clip cycling is off while the monster AI is on (set AiEnabled = false in the config to use it).");
            return;
        }

        _clipIndex = (_clipIndex + 1) % _clips.Length;
        Play(_clips[_clipIndex]);
    }

    private void Play(AnimationClip clip)
    {
        _manualPlayer!.Play(clip, loop: true);
        _monster.Log.LogInfo($"Playing clip {_clipIndex + 1}/{_clips.Length}: {clip.name} " +
                           $"({(clip.legacy ? "legacy" : "playable graph")}, {clip.length:F2}s)");
    }

    private void OnDestroy()
    {
        _manualPlayer?.Stop();

        if (_instance != null)
        {
            Destroy(_instance);
        }

        if (_bundle != null)
        {
            _bundle.Unload(true);
        }
    }
}
