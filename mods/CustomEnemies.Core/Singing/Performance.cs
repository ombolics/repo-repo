using System.Linq;

namespace CustomEnemies.Core.Singing;

/// <summary>
/// One song sung by one player. Every machine in the room has its own copy and feeds it the same batches in the same order, so
/// that all of them come to the same score and verdict.
/// </summary>
public sealed class Performance
{
    private const double SilenceLimit = 6;

    private double _lastNews;

    private Performance(StageStart start, Melody song, double now)
    {
        Start = start;
        Song = song;
        Judge = new SingingJudge(new SongScorer(song, start.Tempo), start.Threshold, start.Patience);
        _lastNews = now;
    }

    public StageStart Start { get; }

    public Melody Song { get; }

    public SingingJudge Judge { get; }

    public MicrophoneState Microphone { get; private set; }

    /// <summary>Null if this version of the mod does not know the song.</summary>
    public static Performance? Begin(StageStart start, double now)
    {
        Melody? song = SongLibrary.All.FirstOrDefault(s => s.Id == start.SongId);
        return song == null ? null : new Performance(start, song, now);
    }

    public void Hear(VoiceBatch batch, double now)
    {
        _lastNews = now;
        Microphone = batch.Microphone;
        Judge.Advance(batch.Time, batch.Frames);
    }

    /// <summary>The singer's game sends nothing: it has no such mod, or the connection is gone.</summary>
    public bool IsAbandoned(double now) => !Judge.IsFinished && now - _lastNews > SilenceLimit;

    /// <summary>What the monster makes of it. A player who cannot be heard for technical reasons is let go.</summary>
    public StageEnd? Outcome(double now)
    {
        return Judge.Verdict switch
        {
            Verdict.Attack => StageEnd.Attack,
            Verdict.Spared => StageEnd.Spared,
            _ => Microphone == MicrophoneState.Missing || IsAbandoned(now) ? StageEnd.Spared : null,
        };
    }
}
