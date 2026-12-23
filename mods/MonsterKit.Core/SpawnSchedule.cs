using System;

namespace MonsterKit.Core;

/// <summary>What the level should do with the monster now.</summary>
public enum SpawnAction
{
    None,
    Spawn,
    Leave,
}

/// <summary>Tunable numbers of <see cref="SpawnSchedule"/>, in seconds.</summary>
public sealed class SpawnScheduleSettings
{
    public float FirstSpawnMin { get; set; } = 60f;

    public float FirstSpawnMax { get; set; } = 180f;

    /// <summary>How long it stays before it leaves by itself.</summary>
    public float StayMin { get; set; } = 90f;

    public float StayMax { get; set; } = 180f;

    /// <summary>Pause between leaving and coming back. Tripled when it was killed, like the game does for its monsters.</summary>
    public float RespawnMin { get; set; } = 60f;

    public float RespawnMax { get; set; } = 150f;
}

/// <summary>
/// The monster's comings and goings in one level: a first visit after a while, a limited stay, a break, and no new visits once
/// every extraction point is done. Create a new one for each level.
/// </summary>
public sealed class SpawnSchedule
{
    private const float DeathPenalty = 3f;

    private readonly SpawnScheduleSettings _settings;
    private readonly IRandomSource _random;
    private float _timer;
    private bool _present;
    private bool _diedThisVisit;

    public SpawnSchedule(SpawnScheduleSettings settings, IRandomSource random)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _timer = Between(settings.FirstSpawnMin, settings.FirstSpawnMax);
    }

    /// <param name="deltaTime">Seconds since the last call.</param>
    /// <param name="present">A monster (alive, or its body) is in the level.</param>
    /// <param name="dead">The monster that is present is dead.</param>
    /// <param name="levelDone">Every extraction point is done; the monster leaves and does not come back.</param>
    public SpawnAction Tick(float deltaTime, bool present, bool dead, bool levelDone)
    {
        if (present != _present)
        {
            _present = present;
            _timer = present
                ? Between(_settings.StayMin, _settings.StayMax)
                : Between(_settings.RespawnMin, _settings.RespawnMax) * (_diedThisVisit ? DeathPenalty : 1f);
            _diedThisVisit = false;
        }

        _diedThisVisit |= present && dead;
        _timer -= Math.Max(0f, deltaTime);

        if (present)
        {
            return !dead && (levelDone || _timer <= 0f) ? SpawnAction.Leave : SpawnAction.None;
        }

        // Asks again on every call until a monster shows up, so a failed spawn (no free spot) is simply retried.
        return !levelDone && _timer <= 0f ? SpawnAction.Spawn : SpawnAction.None;
    }

    private float Between(float min, float max)
    {
        float low = Math.Max(0f, Math.Min(min, max));
        return low + ((Math.Max(low, Math.Max(min, max)) - low) * _random.NextFloat());
    }
}
