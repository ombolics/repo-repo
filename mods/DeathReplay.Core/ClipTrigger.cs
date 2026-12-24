namespace DeathReplay.Core;

/// <summary>Decides which stretch of time becomes a clip: some seconds before the death and some after it.</summary>
public sealed class ClipTrigger
{
    private double _death;
    private double _before;
    private double _after;

    /// <summary>Whether a death happened and the seconds after it are still being recorded.</summary>
    public bool Pending { get; private set; }

    public double Start => _death - _before;

    public double End => _death + _after;

    /// <summary>Starts a clip. Returns false, and changes nothing, while the previous one is still being recorded.</summary>
    public bool Fire(double now, double before, double after)
    {
        if (Pending)
        {
            return false;
        }

        _death = now;
        _before = before;
        _after = after;
        Pending = true;
        return true;
    }

    /// <summary>True exactly once per clip: when its end is reached, or earlier if the recording cannot go on.</summary>
    public bool TryFinish(double now, bool canRecord)
    {
        if (!Pending || (canRecord && now < End))
        {
            return false;
        }

        Pending = false;
        return true;
    }
}
