namespace ExampleMod.Core.Tests;

public sealed class ValueScalerTests
{
    [Theory]
    [InlineData(100, 1f, 100)]
    [InlineData(100, 2f, 200)]
    [InlineData(100, 0.5f, 50)]
    [InlineData(100, 0f, 0)]
    [InlineData(-40, 1.5f, -60)]
    public void Scale_applies_the_multiplier(int value, float multiplier, int expected)
    {
        Assert.Equal(expected, ValueScaler.Scale(value, multiplier));
    }

    [Theory]
    [InlineData(3, 0.5f, 2)]   // 1.5 rounds away from zero
    [InlineData(-3, 0.5f, -2)] // -1.5 rounds away from zero
    [InlineData(10, 0.14f, 1)]
    public void Scale_rounds_to_the_nearest_whole_number(int value, float multiplier, int expected)
    {
        Assert.Equal(expected, ValueScaler.Scale(value, multiplier));
    }

    [Fact]
    public void Scale_clamps_the_multiplier_to_the_allowed_range()
    {
        Assert.Equal(0, ValueScaler.Scale(100, -5f));
        Assert.Equal(100 * (int)ValueScaler.MaxMultiplier, ValueScaler.Scale(100, 1000f));
    }

    [Fact]
    public void Scale_treats_NaN_as_no_change()
    {
        Assert.Equal(42, ValueScaler.Scale(42, float.NaN));
    }

    [Fact]
    public void Scale_does_not_overflow()
    {
        Assert.Equal(int.MaxValue, ValueScaler.Scale(int.MaxValue, ValueScaler.MaxMultiplier));
        Assert.Equal(int.MinValue, ValueScaler.Scale(int.MinValue, ValueScaler.MaxMultiplier));
    }
}
