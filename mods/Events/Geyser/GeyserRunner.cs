using System;
using System.Collections.Generic;
using Events.Core;
using UnityEngine;

namespace Events.Geyser;

/// <summary>
/// Drives one geyser at a time on the host: throws the loot, feeds the carts' content to <see cref="GeyserEvent"/>, shows a
/// greybox HUD and spawns the punishment. Tier 0 (host-only mod): vanilla clients see the loot and the monsters but no HUD.
/// </summary>
internal sealed class GeyserRunner : MonoBehaviour
{
    private const float TallyInterval = 0.5f;

    private readonly List<EventLoot> _loot = new();
    private readonly List<(float At, Launch Launch, PrefabRef Prefab)> _queue = new();
    private readonly List<(float At, int Difficulty)> _pendingMonsters = new();

    private GeyserEvent? _event;
    private Vector3 _origin;
    private float _tallyTimer;
    private float _elapsed;
    private float _punishClock;
    private bool _usedThisLevel;
    private object? _levelToken;
    private GUIStyle? _style;

    private void Start()
    {
        Plugin.Log.LogInfo($"Geyser ready: host presses {Plugin.Settings.TriggerKey.Value} in a level to start it.");
    }

    private void Update()
    {
        try
        {
            if (!Plugin.Settings.Enabled.Value)
            {
                return;
            }

            ResetOnNewLevel();
            TickLoot();

            if (_event is { IsActive: true })
            {
                Step();
            }
            else if (_event is { Phase: GeyserPhase.Failed })
            {
                RunPunishment();
            }

            KeyCode key = Plugin.Settings.TriggerKey.Value;
            if (Hotkey.WasPressedThisFrame(key))
            {
                TryStart();
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Geyser failed and was stopped: {e}");
            _event?.Abort();
            _event = null;
            _pendingMonsters.Clear();
        }
    }

    // The game recreates its per-level singletons on every level, so a changed LevelGenerator means a new level.
    private void ResetOnNewLevel()
    {
        object? token = LevelGenerator.Instance;
        if (ReferenceEquals(token, _levelToken))
        {
            return;
        }

        _levelToken = token;
        _event?.Abort();
        _event = null;
        _loot.Clear();
        _queue.Clear();
        _pendingMonsters.Clear();
        _usedThisLevel = false;
    }

    private bool CanStart(out string reason)
    {
        reason = string.Empty;
        if (!SemiFunc.IsMasterClientOrSingleplayer())
        {
            reason = "only the host can start the geyser";
        }
        else if (_usedThisLevel)
        {
            reason = "one geyser per level";
        }
        else if (!SemiFunc.RunIsLevel())
        {
            reason = "not in a normal level (lobby, shop and arena are excluded)";
        }
        else if (LevelGenerator.Instance == null || RoundDirector.instance == null || EnemyDirector.instance == null)
        {
            reason = "the level is not ready";
        }

        return reason.Length == 0;
    }

    private void TryStart()
    {
        if (!CanStart(out string reason))
        {
            Plugin.Log.LogInfo($"Geyser not started: {reason}.");
            return;
        }

        var cfg = Plugin.Settings;
        List<PrefabRef> candidates = GeyserSpawner.Candidates(cfg.IncludeSmallItems.Value);
        int budget = SupplyPlanner.Budget(GameFields.LevelHaulGoalMax(RoundDirector.instance), cfg.SupplyShareOfLevel.Value);
        int count = SupplyPlanner.ItemCount(budget, cfg.ItemValue.Value, cfg.MaxItems.Value);
        if (candidates.Count == 0 || count == 0)
        {
            Plugin.Log.LogWarning("Geyser not started: no valuable prefab or no budget on this level.");
            return;
        }

        _origin = PlayerAvatar.instance.transform.position + (Vector3.up * 0.5f);
        float gravity = LaunchPlanner.DefaultGravity * cfg.FallGravityScale.Value;
        float airTime = SpawnSchedule.AirTime(cfg.LaunchSpeedUp.Value, gravity);

        // Items are thrown one by one over the countdown; the last one still needs its flight time before the clock runs out.
        float duration = cfg.DurationSeconds.Value;
        float window = Math.Max(1f, Math.Min(duration * cfg.ThrowWindowShare.Value, duration - airTime));

        int seed = Environment.TickCount;
        float[] times = SpawnSchedule.Plan(count, window, seed);
        IReadOnlyList<Launch> launches = LaunchPlanner.Plan(
            count, cfg.MinRadius.Value, cfg.MaxRadius.Value, cfg.LaunchSpeedUp.Value, seed, gravity);

        _loot.Clear();
        _queue.Clear();
        _elapsed = 0f;
        for (int i = 0; i < count; i++)
        {
            _queue.Add((times[i], launches[i], candidates[UnityEngine.Random.Range(0, candidates.Count)]));
        }

        int supply = count * cfg.ItemValue.Value;
        _event = new GeyserEvent(cfg.DurationSeconds.Value, cfg.GraceSeconds.Value);
        _event.Start(supply, SupplyPlanner.Needed(supply, cfg.CatchRatio.Value));
        _usedThisLevel = true;
        _tallyTimer = 0f;
        Plugin.Log.LogInfo($"Geyser started: {count} items over {window:0.#} s (air time {airTime:0.#} s), supply ${supply}, needed ${_event.Needed}.");
    }

    private void Step()
    {
        GeyserEvent e = _event!;
        e.Tick(Time.deltaTime);
        SpawnDue();

        _tallyTimer -= Time.deltaTime;
        if (_tallyTimer <= 0f)
        {
            _tallyTimer = TallyInterval;
            e.ReportCaught(CartTally.Count(_loot));
        }

        if (e.Phase == GeyserPhase.Failed)
        {
            BeginPunishment();
        }

        if (e.IsFinished)
        {
            // What is still in the air or on the way becomes ordinary loot (normal gravity, no more destruction).
            _queue.Clear();
            foreach (EventLoot item in _loot)
            {
                if (item != null)
                {
                    item.GravityScale = 1f;
                }
            }

            Plugin.Log.LogInfo($"Geyser finished: {e.Phase}, caught ${e.Caught} of ${e.Needed} needed (supply ${e.Supply}).");
        }
    }

    private void SpawnDue()
    {
        _elapsed += Time.deltaTime;
        var cfg = Plugin.Settings;
        while (_queue.Count > 0 && _queue[0].At <= _elapsed)
        {
            (float _, Launch launch, PrefabRef prefab) = _queue[0];
            _queue.RemoveAt(0);
            _loot.Add(GeyserSpawner.Spawn(prefab, _origin, launch, cfg.ItemValue.Value, cfg.FallGravityScale.Value));
        }
    }

    private void TickLoot()
    {
        bool sweeping = _event is { IsActive: true };
        foreach (EventLoot item in _loot)
        {
            if (item == null)
            {
                continue;
            }

            item.Tick(Time.deltaTime);
            if (sweeping && GroundSweep.ShouldDestroy(item))
            {
                GroundSweep.Destroy(item);
            }
        }
    }

    private void BeginPunishment()
    {
        var cfg = Plugin.Settings;
        int levels = RunManager.instance.levelsCompleted;
        _punishClock = 0f;
        _pendingMonsters.Clear();
        foreach (MonsterSpawn spawn in PunishmentPlanner.Plan(
                     cfg.PunishmentMonsters.Value, cfg.PunishmentPerLevel.Value, levels, cfg.PunishmentStaggerSeconds.Value, Environment.TickCount))
        {
            _pendingMonsters.Add((spawn.DelaySeconds, spawn.Difficulty));
        }
    }

    private void RunPunishment()
    {
        if (_pendingMonsters.Count == 0)
        {
            return;
        }

        _punishClock += Time.deltaTime;
        while (_pendingMonsters.Count > 0 && _pendingMonsters[0].At <= _punishClock)
        {
            int difficulty = _pendingMonsters[0].Difficulty;
            _pendingMonsters.RemoveAt(0);

            EnemySetup? setup = Punisher.Pick(difficulty);
            Vector3? point = Punisher.SpawnPoint(PlayerAvatar.instance.transform.position);
            if (setup == null || point == null)
            {
                Plugin.Log.LogWarning("A punishment monster was skipped (empty pool or no walkable spawn point).");
                continue;
            }

            LevelGenerator.Instance.EnemySpawn(setup, point.Value);
        }
    }

    private void OnGUI()
    {
        if (_event is not { IsActive: true } e)
        {
            return;
        }

        _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        string text = $"GEYSER   ${e.Caught:N0} / ${e.Needed:N0}   {Mathf.CeilToInt(e.TimeLeft)} s";
        GUI.Label(new Rect(0f, 20f, Screen.width, 40f), text, _style);
    }
}
