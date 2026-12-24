using System;
using ExoticEnemies.Core.Singing;
using Xunit.Abstractions;

namespace ExoticEnemies.Core.Tests.Singing;

public class SingingJudgeTests
{
    private static readonly Melody _song = Melody.JingleBells();
    private readonly ITestOutputHelper _output;

    public SingingJudgeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-24, 0.15)]
    [InlineData(-17.4, 0.4)]
    [InlineData(-12, -0.1)]
    public void Good_singing_is_spared_in_any_key_and_with_some_delay(double key, double delay)
    {
        SingingJudge judge = Perform("good", (n, _) => n.Midi + key, delay);

        Assert.Equal(Verdict.Spared, judge.Verdict);
        Assert.InRange(judge.Final.Score, 0.85, 1);
    }

    [Fact]
    public void Keen_but_sloppy_singing_is_spared()
    {
        // Every note is off by up to 1.5 semitones.
        SingingJudge judge = Perform("sloppy", (n, _) => n.Midi - 19 + (1.5 * Math.Sin(n.StartBeat * 7.3)), 0.2);

        Assert.Equal(Verdict.Spared, judge.Verdict);
    }

    [Fact]
    public void A_monotone_voice_is_attacked()
    {
        Assert.Equal(Verdict.Attack, Perform("monotone", (_, _) => 50, 0).Verdict);
    }

    [Fact]
    public void Talking_the_lyrics_in_rhythm_is_attacked()
    {
        // Speech slides within syllables and drifts down over a phrase, whatever the tune does.
        SingingJudge judge = Perform("talking", (n, t) => 52 + (3 * Math.Sin(n.StartBeat * 2.1)) - (12 * t) - (n.StartBeat % 16 / 4), 0);

        Assert.Equal(Verdict.Attack, judge.Verdict);
    }

    [Fact]
    public void Another_tune_in_the_same_rhythm_is_attacked()
    {
        int[] scale = { 60, 62, 64, 65, 67, 69, 71, 72 };

        Assert.Equal(Verdict.Attack, Perform("other tune", (n, _) => scale[(int)n.StartBeat % 8], 0).Verdict);
    }

    [Fact]
    public void Silence_is_attacked_early()
    {
        SingingJudge judge = VoiceSynth.Perform(_song, new float[1]);

        Assert.Equal(Verdict.Attack, judge.Verdict);
        Assert.InRange(judge.AttackTime, 6.9, 7.3);
    }

    [Fact]
    public void Stopping_half_way_is_attacked()
    {
        float[] samples = VoiceSynth.Sing(_song, (n, _) => n.Midi - 12);
        double duration = new SongScorer(_song).Duration;
        int middle = (int)(duration / 2 * VoiceSynth.Rate);
        Array.Clear(samples, middle, samples.Length - middle);

        SingingJudge judge = VoiceSynth.Perform(_song, samples);

        Assert.Equal(Verdict.Attack, judge.Verdict);
        Assert.InRange(judge.AttackTime, duration / 2, duration);
    }

    private SingingJudge Perform(string name, Func<MelodyNote, double, double> pitch, double delay)
    {
        SingingJudge judge = VoiceSynth.Perform(_song, VoiceSynth.Sing(_song, pitch, delay));
        _output.WriteLine($"{name}: {judge.Verdict} at {judge.AttackTime:0.0}, final {judge.Final}");
        return judge;
    }
}
