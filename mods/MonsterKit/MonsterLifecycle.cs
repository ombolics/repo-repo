using System;
using System.Collections.Generic;
using System.Linq;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Lets the monster come and go by itself in each level (switched off by default). It is the game director's job in small: the
/// monster is not registered with the game, so the real director does not know about it.
/// </summary>
internal sealed class MonsterLifecycle : MonoBehaviour
{
    private const float SpawnDistance = 18f;
    private const float Interval = 0.5f;

    private readonly List<PlayerAvatar> _players = new List<PlayerAvatar>();
    private MonsterContext _monster = null!;
    private MonsterRunner _runner = null!;
    private LevelGenerator? _level;
    private SpawnSchedule? _schedule;
    private float _timer;
    private bool _failed;

    public void Initialize(MonsterRunner runner, MonsterContext monster)
    {
        _runner = runner;
        _monster = monster;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_failed || _timer < Interval)
        {
            return;
        }

        float elapsed = _timer;
        _timer = 0f;
        MonsterConfig config = _monster.Config;
        if (!config.Enabled.Value || !config.AutoSpawn.Value || !config.AiEnabled.Value)
        {
            _schedule = null;
            return;
        }

        try
        {
            Step(elapsed, config);
        }
        catch (Exception e)
        {
            _failed = true;
            _monster.Log.LogError($"Automatic spawning stopped after an error: {e}");
        }
    }

    private void Step(float elapsed, MonsterConfig config)
    {
        LevelGenerator level = LevelGenerator.Instance;
        if (level == null || !level.Generated || GameManager.instance == null || RunManager.instance == null
            || !SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.RunIsLevel())
        {
            _schedule = null;
            return;
        }

        if (_schedule == null || _level != level)
        {
            _level = level;
            _schedule = new SpawnSchedule(
                new SpawnScheduleSettings
                {
                    FirstSpawnMin = config.FirstSpawnMin.Value,
                    FirstSpawnMax = config.FirstSpawnMax.Value,
                    StayMin = config.StayMin.Value,
                    StayMax = config.StayMax.Value,
                    RespawnMin = config.RespawnMin.Value,
                    RespawnMax = config.RespawnMax.Value,
                },
                new SystemRandomSource());
        }

        GameObject? instance = _runner.Instance;
        MonsterController? monster = instance != null ? instance.GetComponent<MonsterController>() : null;
        switch (_schedule.Tick(elapsed, monster != null, monster != null && monster.IsDead, GameFields.IsLevelDone()))
        {
            case SpawnAction.Leave:
                monster!.RequestLeave();
                break;
            case SpawnAction.Spawn:
                Vector3? spot = FindSpot();
                if (spot.HasValue && _runner.SpawnMonster(spot.Value, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f)) == null)
                {
                    _failed = true; // no bundle or no model; the reason has been logged
                }

                break;
        }
    }

    // A level point away from every player and out of their sight, like the game picks for its monsters.
    private Vector3? FindSpot()
    {
        PlayerSight.Living(_players);
        int mask = SemiFunc.LayerMaskGetVisionObstruct();
        List<LevelPoint> startRoom = SemiFunc.LevelPointsGetInStartRoom();
        Vector3[] spots = SemiFunc.LevelPointsGetAll()
            .Where(p => p != null && !p.Truck && !startRoom.Contains(p))
            .Select(p => p.transform.position)
            .Where(p => _players.All(player => Vector3.Distance(player.transform.position, p) >= SpawnDistance
                                               && !PlayerSight.IsClear(PlayerSight.EyesOf(player), p + Vector3.up, mask)))
            .ToArray();
        return spots.Length > 0 ? spots[UnityEngine.Random.Range(0, spots.Length)] : (Vector3?)null;
    }
}
