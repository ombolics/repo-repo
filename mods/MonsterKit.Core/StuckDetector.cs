namespace MonsterKit.Core;

/// <summary>Notices that a body which wants to move is not getting anywhere.</summary>
public sealed class StuckDetector
{
    private readonly float _patience;
    private readonly float _minimumProgress;
    private float _timer;
    private float _travelled;

    /// <param name="patience">Length of the window in seconds.</param>
    /// <param name="minimumProgress">Distance (metres) that has to be covered within the window.</param>
    public StuckDetector(float patience = 3f, float minimumProgress = 0.5f)
    {
        _patience = patience;
        _minimumProgress = minimumProgress;
    }

    /// <summary>Returns true once at the end of a window without enough progress. Standing still on purpose resets it.</summary>
    public bool Tick(float deltaTime, bool wantsToMove, float movedDistance)
    {
        if (!wantsToMove)
        {
            _timer = 0f;
            _travelled = 0f;
            return false;
        }

        _timer += deltaTime;
        _travelled += movedDistance;
        if (_timer < _patience)
        {
            return false;
        }

        bool stuck = _travelled < _minimumProgress;
        _timer = 0f;
        _travelled = 0f;
        return stuck;
    }
}
