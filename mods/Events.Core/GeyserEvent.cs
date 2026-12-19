using System;

namespace Events.Core;

/// <summary>
/// The rules of one geyser run as a small state machine: a countdown, a needed value and the value caught so far.
/// The game side feeds it time (<see cref="Tick"/>) and the carts' current content (<see cref="ReportCaught"/>) and
/// reads the outcome. It never touches game objects, so every rule is unit-tested.
/// </summary>
public sealed class GeyserEvent
{
    private readonly float _durationSeconds;
    private readonly float _graceSeconds;
    private float _graceLeft;

    public GeyserEvent(float durationSeconds, float graceSeconds)
    {
        _durationSeconds = Math.Max(1f, durationSeconds);
        _graceSeconds = Math.Max(0f, graceSeconds);
    }

    public GeyserPhase Phase { get; private set; } = GeyserPhase.Idle;

    /// <summary>Total value of the loot the geyser threw.</summary>
    public int Supply { get; private set; }

    /// <summary>Value that has to sit in carts to win.</summary>
    public int Needed { get; private set; }

    /// <summary>Value of the event's own valuables in carts right now (can drop again when an item is taken out or breaks).</summary>
    public int Caught { get; private set; }

    /// <summary>Seconds left of the main countdown; 0 once it is over.</summary>
    public float TimeLeft { get; private set; }

    public bool IsFinished => Phase is GeyserPhase.Succeeded or GeyserPhase.Failed or GeyserPhase.Aborted;

    public bool IsActive => Phase is GeyserPhase.Running or GeyserPhase.Grace;

    /// <summary>Starts the countdown. Ignored unless the event is idle. A <paramref name="needed"/> of 0 or less wins at once.</summary>
    public void Start(int supply, int needed)
    {
        if (Phase != GeyserPhase.Idle)
        {
            return;
        }

        Supply = Math.Max(0, supply);
        Needed = Math.Max(0, needed);
        TimeLeft = _durationSeconds;
        Phase = GeyserPhase.Running;
        Evaluate();
    }

    /// <summary>Advances the clock. Negative or NaN steps are ignored.</summary>
    public void Tick(float deltaSeconds)
    {
        if (!IsActive || !(deltaSeconds > 0f))
        {
            return;
        }

        if (Phase == GeyserPhase.Running)
        {
            TimeLeft = Math.Max(0f, TimeLeft - deltaSeconds);
            if (TimeLeft <= 0f)
            {
                _graceLeft = _graceSeconds;
                Phase = GeyserPhase.Grace;
            }
        }
        else
        {
            _graceLeft -= deltaSeconds;
        }

        if (Phase == GeyserPhase.Grace && _graceLeft <= 0f)
        {
            Phase = GeyserPhase.Failed;
        }
    }

    /// <summary>Reports the carts' current content. Success is latched the moment <see cref="Needed"/> is reached.</summary>
    public void ReportCaught(int caught)
    {
        if (!IsActive)
        {
            return;
        }

        Caught = Math.Max(0, caught);
        Evaluate();
    }

    /// <summary>Ends a running event without outcome (level over, all players dead). No-op once finished.</summary>
    public void Abort()
    {
        if (Phase is GeyserPhase.Running or GeyserPhase.Grace)
        {
            Phase = GeyserPhase.Aborted;
        }
    }

    private void Evaluate()
    {
        if (IsActive && Caught >= Needed)
        {
            Phase = GeyserPhase.Succeeded;
        }
    }
}
