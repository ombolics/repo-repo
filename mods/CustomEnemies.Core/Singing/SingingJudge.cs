using System.Collections.Generic;

namespace CustomEnemies.Core.Singing;

public enum Verdict
{
    Listening,
    Attack,
    Spared,
}

/// <summary>Follows one performance and decides whether the monster would attack.</summary>
public sealed class SingingJudge
{
    private const double Window = 6;
    private const double WarmUp = 4;
    private const double Interval = 0.25;

    /// <summary>Singing arrives late (reaction time, microphone delay), so judge a little behind the clock.</summary>
    private const double Tail = 0.6;

    private readonly double _threshold;
    private readonly double _patience;
    private readonly List<PitchFrame> _frames = new();
    private double _nextCheck = WarmUp;
    private double _belowSince = double.NaN;

    /// <param name="scorer">The song to compare with.</param>
    /// <param name="threshold">Score (0 to 1) under which the singing is not accepted.</param>
    /// <param name="patience">Seconds the score may stay under the threshold before the monster attacks.</param>
    public SingingJudge(SongScorer scorer, double threshold, double patience)
    {
        Scorer = scorer;
        _threshold = threshold;
        _patience = patience;
        PatienceLeft = patience;
    }

    public double Threshold => _threshold;

    public SongScorer Scorer { get; }

    public IReadOnlyList<PitchFrame> Frames => _frames;

    /// <summary>Score of the last few seconds.</summary>
    public SongScore Live { get; private set; }

    /// <summary>Score of the whole song. Set when it is over.</summary>
    public SongScore Final { get; private set; }

    /// <summary>The first decision stays: once the monster attacks, better singing does not undo it.</summary>
    public Verdict Verdict { get; private set; }

    /// <summary>Song time of the attack, NaN if there was none.</summary>
    public double AttackTime { get; private set; } = double.NaN;

    public bool HasLiveScore { get; private set; }

    public bool IsFinished { get; private set; }

    /// <summary>Seconds left until the attack, or the full patience while the singing is accepted.</summary>
    public double PatienceLeft { get; private set; }

    /// <summary>Adds the newly heard frames and updates the verdict for the given song time.</summary>
    public void Advance(double songTime, IEnumerable<PitchFrame> heard)
    {
        if (IsFinished)
        {
            return;
        }

        _frames.AddRange(heard);
        while (_nextCheck <= songTime && _nextCheck <= Scorer.Duration)
        {
            Check(_nextCheck);
            _nextCheck += Interval;
        }

        if (songTime >= Scorer.Duration + Tail)
        {
            Final = ScoreWhole();
            IsFinished = true;
            if (Verdict == Verdict.Listening)
            {
                Verdict = Final.Score >= _threshold ? Verdict.Spared : Verdict.Attack;
                AttackTime = Verdict == Verdict.Attack ? Scorer.Duration : double.NaN;
            }
        }
    }

    /// <summary>Settles an open verdict from outside, for example because the player ran away. Nothing is judged afterwards.</summary>
    public void Conclude(Verdict verdict, double songTime)
    {
        if (Verdict == Verdict.Listening)
        {
            Verdict = verdict;
            AttackTime = verdict == Verdict.Attack ? songTime : double.NaN;
        }
    }

    // A song is short enough to be over before the patience is: whoever sings only one half must not get away with it.
    private SongScore ScoreWhole()
    {
        SongScore whole = Scorer.Score(_frames, 0, Scorer.Duration);
        double middle = Scorer.Duration / 2;
        double weaker = System.Math.Min(
            Scorer.Score(_frames, 0, middle).Score,
            Scorer.Score(_frames, middle, Scorer.Duration).Score);
        return whole with { Score = System.Math.Min(whole.Score, 2 * weaker) };
    }

    private void Check(double time)
    {
        double to = time - Tail;
        Live = Scorer.Score(_frames, to - Window, to);
        HasLiveScore = true;
        if (Live.Score >= _threshold)
        {
            _belowSince = double.NaN;
            PatienceLeft = _patience;
            return;
        }

        if (double.IsNaN(_belowSince))
        {
            _belowSince = time;
        }

        PatienceLeft = System.Math.Max(0, _patience - (time - _belowSince));
        if (PatienceLeft <= 0 && Verdict == Verdict.Listening)
        {
            Verdict = Verdict.Attack;
            AttackTime = time;
        }
    }
}
