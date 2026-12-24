using System;

namespace BetterUtilities.Core.Structures;

public enum StructurePhase
{
    /// <summary>Jumping into shape.</summary>
    Unfolding,

    Standing,

    /// <summary>The last seconds: it creaks and shakes.</summary>
    Creaking,

    /// <summary>Its time is up.</summary>
    Over,
}

/// <summary>The clock of one structure. It runs on every machine for the show; the host's one decides when it falls.</summary>
public sealed class StructureLife
{
    public const float UnfoldSeconds = 0.9f;

    /// <summary>How long before the end the warning starts (at most a third of the whole time).</summary>
    public const float WarningSeconds = 5f;

    private readonly float _seconds;
    private readonly float _warnAt;

    public StructureLife(float seconds)
    {
        _seconds = Math.Max(UnfoldSeconds, seconds);
        _warnAt = _seconds - Math.Min(WarningSeconds, _seconds / 3f);
    }

    public float Age { get; private set; }

    /// <summary>How long it stands.</summary>
    public float Seconds => _seconds;

    public StructurePhase Phase =>
        Age >= _seconds ? StructurePhase.Over
        : Age < UnfoldSeconds ? StructurePhase.Unfolding
        : Age >= _warnAt ? StructurePhase.Creaking
        : StructurePhase.Standing;

    /// <summary>0 until the warning, then rising to 1 at the collapse.</summary>
    public float Danger => Math.Min(1f, Math.Max(0f, (Age - _warnAt) / (_seconds - _warnAt)));

    /// <summary>How long it is overdue; a client whose host went silent uses this to clean up on its own.</summary>
    public float Overdue => Math.Max(0f, Age - _seconds);

    /// <returns>True if the phase changed.</returns>
    public bool Tick(float deltaTime)
    {
        StructurePhase before = Phase;
        Age += deltaTime;
        return Phase != before;
    }
}
