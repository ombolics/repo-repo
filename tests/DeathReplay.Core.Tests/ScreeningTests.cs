using System;

namespace DeathReplay.Core.Tests;

public sealed class ScreeningTests
{
    [Theory]
    [InlineData(0, 0, -2)]
    [InlineData(2, 0, 0)]
    [InlineData(11, 0, 9)]
    [InlineData(12, 1, -2)]
    [InlineData(15, 1, 1)]
    public void Clips_follow_each_other_with_a_title_before_each(double elapsed, int clip, double position)
    {
        var screening = new Screening(new double[] { 10, 5 }, titleSeconds: 2);

        Assert.True(screening.TryGet(elapsed, out int actualClip, out double actualPosition));
        Assert.Equal(clip, actualClip);
        Assert.Equal(position, actualPosition, 6);
    }

    [Fact]
    public void The_screening_ends_after_the_last_clip()
    {
        Assert.False(new Screening(new double[] { 10, 5 }, 2).TryGet(19, out _, out _));
        Assert.False(new Screening(Array.Empty<double>(), 2).TryGet(0, out _, out _));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0.05, 0)]
    [InlineData(0.1, 1)]
    [InlineData(0.25, 2)]
    [InlineData(9, 3)]
    public void FrameAt_picks_the_last_frame_that_is_due(double position, int expected)
    {
        Assert.Equal(expected, Screening.FrameAt(new[] { 0, 0.1, 0.2, 0.3 }, position));
    }

    [Fact]
    public void FrameAt_reports_an_empty_clip()
    {
        Assert.Equal(-1, Screening.FrameAt(Array.Empty<double>(), 1));
    }
}
