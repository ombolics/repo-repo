using System;

namespace RepoDevTools.Core.Tests;

public sealed class CurveSamplingTests
{
    [Fact]
    public void Grid_has_eleven_points_from_0_to_exactly_1_by_default()
    {
        float[] grid = CurveSampling.Grid();

        Assert.Equal(11, grid.Length);
        Assert.Equal(0f, grid[0]);
        Assert.Equal(0.3f, grid[3]);
        Assert.Equal(1f, grid[10]);
    }

    [Fact]
    public void Grid_with_one_step_is_just_the_two_ends()
    {
        Assert.Equal(new[] { 0f, 1f }, CurveSampling.Grid(1));
    }

    [Fact]
    public void Grid_rejects_zero_steps()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveSampling.Grid(0));
    }
}
