using System;

namespace BetterUtilities.Core.Decoy;

public enum DecoyPhase
{
    /// <summary>In the air, or just landed and not awake yet.</summary>
    Flying,

    /// <summary>Making a racket: monsters come for it.</summary>
    Luring,

    /// <summary>Over; see <see cref="DecoyLife.End"/>.</summary>
    Gone,
}

public enum DecoyEnd : byte
{
    None = 0,

    /// <summary>The spring ran down.</summary>
    WoundDown = 1,

    /// <summary>Monsters smashed it.</summary>
    Smashed = 2,

    /// <summary>It never landed (fell into a pit), or the host did not accept the throw.</summary>
    Lost = 3,
}

/// <summary>The life of one decoy, decided on the host: land, wake up, lure, and end by time or by monsters.</summary>
public sealed class DecoyLife
{
    /// <summary>Pause between the landing and the first noise.</summary>
    public const float WakeDelay = 0.45f;

    /// <summary>A decoy that has touched nothing for this long is lost.</summary>
    public const float LongestFlight = 6f;

    private readonly float _lureSeconds;
    private readonly float _smashSeconds;
    private float _clock;
    private float _mauled;
    private bool _landed;

    /// <param name="lureSeconds">How long it makes noise.</param>
    /// <param name="smashSeconds">How long monsters have to be at it to break it; 0 or less means they cannot.</param>
    public DecoyLife(float lureSeconds, float smashSeconds)
    {
        _lureSeconds = lureSeconds;
        _smashSeconds = smashSeconds;
    }

    public DecoyPhase Phase { get; private set; } = DecoyPhase.Flying;

    public DecoyEnd End { get; private set; }

    /// <summary>The decoy touched something. Only the first time counts.</summary>
    public void Land()
    {
        if (!_landed && Phase == DecoyPhase.Flying)
        {
            _landed = true;
            _clock = 0f;
        }
    }

    /// <summary>It is out of the level: over at once.</summary>
    public void Lose() => Finish(DecoyEnd.Lost);

    /// <param name="deltaTime">Seconds since the last call.</param>
    /// <param name="monstersAtIt">Monsters within reach of the decoy.</param>
    /// <returns>True if the phase changed.</returns>
    public bool Tick(float deltaTime, int monstersAtIt)
    {
        DecoyPhase before = Phase;
        _clock += deltaTime;
        if (Phase == DecoyPhase.Flying)
        {
            if (_landed && _clock >= WakeDelay)
            {
                Phase = DecoyPhase.Luring;
                _clock = 0f;
            }
            else if (!_landed && _clock >= LongestFlight)
            {
                Finish(DecoyEnd.Lost);
            }
        }
        else if (Phase == DecoyPhase.Luring)
        {
            // Time adds up instead of starting over, so a monster that steps back and forth still breaks it.
            _mauled += monstersAtIt > 0 ? deltaTime : 0f;
            if (_smashSeconds > 0f && _mauled >= _smashSeconds)
            {
                Finish(DecoyEnd.Smashed);
            }
            else if (_clock >= _lureSeconds)
            {
                Finish(DecoyEnd.WoundDown);
            }
        }

        return Phase != before;
    }

    private void Finish(DecoyEnd end)
    {
        if (Phase != DecoyPhase.Gone)
        {
            Phase = DecoyPhase.Gone;
            End = end;
        }
    }
}
