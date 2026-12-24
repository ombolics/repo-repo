using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterKit;

/// <summary>
/// One monster as a kind of enemy the game knows. Its prefab is a copy, made while the game runs, of one of the game's own
/// monsters without that monster's behaviour and looks: what stays is the part that all of them share (health, physics body,
/// grabbing, stun, NavMesh agent, network views, timers). <see cref="GameEnemyBody"/> on it brings in the kit's brain and model.
/// </summary>
internal sealed class GameEnemyKind
{
    // The best fit: invisible in the game, so there is next to nothing to take off, about two metres tall, medium, danger level 2.
    private const string BaseName = "EnemyHidden";
    private const string BasePath = "Enemies/Enemy - Hidden";

    private const int Endless = 1_000_000;

    private static readonly List<GameEnemyKind> Kinds = new List<GameEnemyKind>();

    private GameObject? _holder;
    private GameObject? _template;
    private EnemySetup? _setup;
    private bool _failed;
    private bool _toldMissing;

    private GameEnemyKind(MonsterContext monster, MonsterRunner runner)
    {
        Monster = monster;
        Runner = runner;
        Path = "Enemies/Enemy - " + monster.Definition.Title;
        PlayerProperty = $"MonsterKit/{monster.Channel}";
    }

    public static IReadOnlyList<GameEnemyKind> All => Kinds;

    public MonsterContext Monster { get; }

    public MonsterRunner Runner { get; }

    /// <summary>All of this kind that exist, also those the game has put away for now.</summary>
    public List<GameEnemyBody> Bodies { get; } = new List<GameEnemyBody>();

    /// <summary>Set on every player whose game can create this monster; see <see cref="EverybodyHasIt"/>.</summary>
    public string PlayerProperty { get; }

    public bool IsReady => _template != null;

    /// <summary>What the game loads it by, the same on every machine.</summary>
    private string Path { get; }

    public static GameEnemyKind Add(MonsterContext monster, MonsterRunner runner)
    {
        var kind = new GameEnemyKind(monster, runner);
        Kinds.Add(kind);
        return kind;
    }

    public static GameEnemyKind? Find(string enemyName) => Kinds.FirstOrDefault(k => k.Monster.Definition.Title == enemyName);

    /// <summary>Called at the start of every level, because the game empties its prefab lists there.</summary>
    public void Register()
    {
        if (_failed || !Monster.Config.Enabled.Value || !Monster.Config.AiEnabled.Value)
        {
            return;
        }

        try
        {
            if (_template == null)
            {
                Build();
            }

            RunManager run = RunManager.instance;
            object multiplayerPool = Read(typeof(RunManager), run, "multiplayerPool");
            ((IDictionary)Read(typeof(RunManager), run, "singleplayerPool"))[Path] = _template;
            ((IDictionary)Read(multiplayerPool.GetType(), multiplayerPool, "ResourceCache"))[Path] = _template;
        }
        catch (Exception e)
        {
            _failed = true;
            Monster.Log.LogError($"Could not be made one of the game's monsters, so it will not appear: {e}");
            if (_holder != null)
            {
                Object.Destroy(_holder);
            }

            _template = null;
        }
    }

    /// <summary>
    /// Puts the monster into, or takes it out of, a list the game is about to pick from. At most one per level: there is one
    /// demand per definition, and two of them would talk over each other.
    /// </summary>
    public void Offer(EnemyDirector director, List<EnemySetup> list, ICollection<EnemySetup> picked)
    {
        if (_setup == null || list != director.enemiesDifficulty2)
        {
            return;
        }

        bool wanted = IsReady && Monster.Config.Enabled.Value && Monster.Config.InRotation!.Value && !picked.Contains(_setup) && EverybodyHasIt();
        if (!wanted)
        {
            list.Remove(_setup);
        }
        else if (!list.Contains(_setup))
        {
            list.Add(_setup);
        }
    }

    /// <summary>
    /// A game that does not know the monster cannot create it, and the game throws such a player out of the level. So it only
    /// appears when everybody in the room has it.
    /// </summary>
    public bool EverybodyHasIt()
    {
        if (!MonsterNetwork.InMultiplayer)
        {
            return true;
        }

        int missing = PhotonNetwork.PlayerList.Count(p => !p.CustomProperties.ContainsKey(PlayerProperty));
        if (missing > 0 && !_toldMissing)
        {
            Monster.Log.LogWarning($"{missing} player(s) in this room do not have this monster (mod missing or switched off): it stays away.");
        }

        _toldMissing = missing > 0;
        return missing == 0;
    }

    /// <summary>The test key: brings the level's monster here, and creates it first if the level has none.</summary>
    public void Summon(Vector3 position, Quaternion rotation)
    {
        LevelGenerator level = LevelGenerator.Instance;
        if (level == null || !level.Generated || !SemiFunc.RunIsLevel())
        {
            Monster.Log.LogWarning("It can only be called inside a level.");
            return;
        }

        if (!IsReady || !EverybodyHasIt())
        {
            Monster.Log.LogWarning("It cannot be called: it is not available to everybody here (see above).");
            return;
        }

        if (Bodies.Count == 0)
        {
            level.EnemySpawn(_setup!, position);
        }

        if (Bodies.Count == 0)
        {
            Monster.Log.LogError("The game did not create it.");
            return;
        }

        Bodies[0].Summon(position, rotation);
    }

    public void Tick()
    {
        foreach (GameEnemyBody body in Bodies)
        {
            body.TickSummon();
        }
    }

    private void Build()
    {
        if (!Runner.EnsurePrefab())
        {
            throw new InvalidOperationException("its model is missing (see above)");
        }

        GameObject original = Resources.Load<GameObject>(BasePath);
        if (original == null)
        {
            throw new InvalidOperationException($"the game has no '{BasePath}' any more");
        }

        // Inside a switched-off parent nothing wakes up while it is taken apart, and the copy itself still counts as switched on.
        _holder = new GameObject($"MonsterKit {Monster.Definition.Name} prefab") { hideFlags = HideFlags.HideAndDontSave };
        _holder.SetActive(false);
        Object.DontDestroyOnLoad(_holder);
        GameObject copy = Object.Instantiate(original, _holder.transform);
        copy.name = "Enemy - " + Monster.Definition.Title;

        EnemyParent parent = Need<EnemyParent>(copy);
        Enemy enemy = Need<Enemy>(copy);
        EnemyHealth health = Need<EnemyHealth>(copy);
        EnemyRigidbody body = Need<EnemyRigidbody>(copy);
        Need<EnemyStateStunned>(copy);
        Need<EnemyStateSpawn>(copy);
        Need<EnemyNavMeshAgent>(copy);
        TakeOff(copy, parent, body);

        parent.enemyName = Monster.Definition.Title;
        AccessTools.Field(typeof(EnemyParent), "enemyNameLocalized")?.SetValue(parent, null);

        int maximum = Monster.Config.MaxHealth.Value;
        health.health = maximum > 0 ? maximum : Endless;
        health.spawnValuable = Monster.Config.DropValuable.Value;
        Shape(body, enemy);
        enemy.gameObject.AddComponent<GameEnemyBody>();

        var prefab = new PrefabRef();
        prefab.SetPrefab(copy, Path);
        _setup = ScriptableObject.CreateInstance<EnemySetup>();
        _setup.name = copy.name;
        _setup.hideFlags = HideFlags.HideAndDontSave; // the run remembers which setups it had, across levels
        _setup.spawnObjects = new List<PrefabRef> { prefab };

        // Newer than the reference assemblies: 1 = finalized, 0 = the developers' work in progress.
        FieldInfo? status = AccessTools.Field(typeof(EnemySetup), "status");
        status?.SetValue(_setup, Enum.ToObject(status.FieldType, 1));

        _template = copy;
        Monster.Log.LogInfo($"Is one of the game's monsters now: {health.health} health, danger level {(int)parent.difficulty + 1}, " +
                            $"{(Monster.Config.InRotation!.Value ? "picked at random for levels" : "only on the spawn key")}.");
    }

    // The original's behaviour, sounds and particles.
    private static void TakeOff(GameObject copy, EnemyParent parent, EnemyRigidbody body)
    {
        foreach (Transform child in copy.transform.Cast<Transform>().ToArray())
        {
            if (child.gameObject != parent.EnableObject)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        foreach (MonoBehaviour part in copy.GetComponentsInChildren<MonoBehaviour>(true).ToArray())
        {
            if (part == null || !part.GetType().Name.StartsWith(BaseName, StringComparison.Ordinal))
            {
                continue;
            }

            // Its looks and sounds hang on an object of their own below the body.
            if (part.transform.parent == body.transform)
            {
                Object.DestroyImmediate(part.gameObject);
            }
            else
            {
                Object.DestroyImmediate(part);
            }
        }
    }

    private void Shape(EnemyRigidbody body, Enemy enemy)
    {
        GameEnemySettings shape = Monster.Definition.GameEnemy!;
        float feet = GameEnemyBody.FeetBelow(body, enemy);
        PhysGrabObjectCollider? grabbable = body.GetComponentsInChildren<PhysGrabObjectCollider>(true)
            .FirstOrDefault(c => c.GetComponent<CapsuleCollider>() != null);
        if (grabbable == null)
        {
            throw new InvalidOperationException("the body has no capsule to grab");
        }

        CapsuleCollider capsule = grabbable.GetComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.center = Vector3.zero;
        capsule.radius = shape.Radius;
        capsule.height = Mathf.Max(shape.Height, shape.Radius * 2f);
        capsule.transform.localScale = Vector3.one;
        capsule.transform.localRotation = Quaternion.identity;
        capsule.transform.localPosition = new Vector3(0f, (capsule.height * 0.5f) - feet, 0f);
    }

    private static T Need<T>(GameObject copy)
        where T : Component
    {
        T part = copy.GetComponentInChildren<T>(true);
        return part != null ? part : throw new InvalidOperationException($"the game's monster has no {typeof(T).Name}");
    }

    private static object Read(Type type, object instance, string field)
    {
        return AccessTools.Field(type, field)?.GetValue(instance) ?? throw new MissingFieldException(type.Name, field);
    }
}
