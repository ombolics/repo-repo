using System;
using System.Collections.Generic;
using System.Linq;
using CustomEnemies.Core.Singing;

namespace CustomEnemies.Core.Tests.Singing;

public class PitchTrackerTests
{
    [Theory]
    [InlineData(48000, 110)]
    [InlineData(48000, 440)]
    [InlineData(24000, 220)]
    [InlineData(16000, 659.26)]
    public void A_steady_tone_is_heard_at_its_pitch(int rate, double hz)
    {
        List<PitchFrame> frames = Track(rate, i => 0.2 * Math.Sin(2 * Math.PI * hz * i / rate));

        double expected = 69 + (12 * Math.Log2(hz / 440));
        Assert.NotEmpty(frames);
        Assert.All(frames, f => Assert.InRange(f.Midi, expected - 0.2, expected + 0.2));
    }

    [Fact]
    public void Silence_and_noise_have_no_pitch()
    {
        var random = new Random(3);

        Assert.All(Track(48000, _ => 0), f => Assert.False(f.IsVoiced));
        Assert.True(Track(48000, _ => (random.NextDouble() - 0.5) * 0.4).Count(f => f.IsVoiced) <= 2);
    }

    private static List<PitchFrame> Track(int rate, Func<int, double> signal)
    {
        var tracker = new PitchTracker(rate);
        float[] samples = Enumerable.Range(0, rate).Select(i => (float)signal(i)).ToArray();
        var frames = new List<PitchFrame>();
        tracker.Push(samples, samples.Length, 1, frames);
        return frames;
    }
}
