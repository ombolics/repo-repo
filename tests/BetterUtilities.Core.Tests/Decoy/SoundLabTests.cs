using System;
using System.Linq;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Tests.Decoy;

public sealed class SoundLabTests
{
    public static TheoryData<string, Func<float[]>> All => new()
    {
        { "throw", () => SoundLab.Throw(1) },
        { "clank", () => SoundLab.Clank(1) },
        { "wind up", () => SoundLab.WindUp(1) },
        { "babble", () => SoundLab.Babble(1) },
        { "another babble", () => SoundLab.Babble(5) },
        { "break", () => SoundLab.Break(1) },
        { "ready", SoundLab.Ready },
        { "refuse", SoundLab.Refuse },
    };

    [Theory]
    [MemberData(nameof(All))]
    public void Every_sound_is_audible_clean_and_short(string name, Func<float[]> make)
    {
        float[] samples = make();

        Assert.All(samples, s => Assert.True(s >= -1f && s <= 1f, name)); // also false for NaN
        Assert.True(Math.Sqrt(samples.Average(s => (double)s * s)) > 0.03, name + " is too quiet");
        Assert.InRange(samples.Length / (float)SoundLab.SampleRate, 0.1f, 2f);
        Assert.Equal(0f, samples[0]);
        Assert.Equal(0f, samples[^1]);
        Assert.InRange(samples.Average(), -0.1f, 0.1f); // no constant offset, which would click
    }

    [Fact]
    public void The_same_seed_gives_the_same_babble_and_another_seed_another()
    {
        Assert.Equal(SoundLab.Babble(3), SoundLab.Babble(3));
        Assert.NotEqual(SoundLab.Babble(3), SoundLab.Babble(4));
    }
}
