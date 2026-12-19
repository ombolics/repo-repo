namespace RepoDevTools.Core.Tests;

public sealed class DifficultyAxisTests
{
    [Theory]
    [InlineData(0, 0f)]
    [InlineData(9, 1f)]
    [InlineData(15, 1f)]
    [InlineData(-3, 0f)]
    public void Multiplier1_rises_from_0_to_1_over_the_first_ten_levels(int levelsCompleted, float expected)
    {
        Assert.Equal(expected, DifficultyAxis.Multiplier1(levelsCompleted));
    }

    [Fact]
    public void Multiplier1_steps_by_one_ninth()
    {
        Assert.Equal(3 / 9f, DifficultyAxis.Multiplier1(3));
    }

    [Theory]
    [InlineData(9, 0f)]
    [InlineData(10, 0.1f)]
    [InlineData(19, 1f)]
    [InlineData(25, 1f)]
    public void Multiplier2_starts_at_level_10_and_reaches_1_at_level_19(int levelsCompleted, float expected)
    {
        Assert.Equal(expected, DifficultyAxis.Multiplier2(levelsCompleted));
    }

    [Theory]
    [InlineData(19, 0f)]
    [InlineData(20, 0.1f)]
    [InlineData(29, 1f)]
    public void Multiplier3_starts_at_level_20_and_reaches_1_at_level_29(int levelsCompleted, float expected)
    {
        Assert.Equal(expected, DifficultyAxis.Multiplier3(levelsCompleted));
    }

    [Fact]
    public void The_default_sampling_grid_hits_the_exact_multiplier_2_values_of_levels_10_to_19()
    {
        float[] grid = CurveSampling.Grid();
        for (int level = 10; level <= 19; level++)
        {
            Assert.Equal(grid[level - 9], DifficultyAxis.Multiplier2(level));
        }
    }
}
