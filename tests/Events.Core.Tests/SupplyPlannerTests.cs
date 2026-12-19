using Events.Core;

namespace Events.Core.Tests;

public sealed class SupplyPlannerTests
{
    [Theory]
    [InlineData(100_000, 0.25f, 25_000)]
    [InlineData(100_000, 2f, 100_000)] // a share above 100% is capped at the whole level
    [InlineData(100_000, 0f, 0)]
    [InlineData(0, 0.25f, 0)]
    [InlineData(100_000, float.NaN, 0)]
    public void Budget_is_a_capped_share_of_the_levels_total_value(int haulGoalMax, float share, int expected)
    {
        Assert.Equal(expected, SupplyPlanner.Budget(haulGoalMax, share));
    }

    [Theory]
    [InlineData(10_000, 500, 40, 20)]
    [InlineData(10_000, 500, 10, 10)] // limited by maxItems
    [InlineData(100, 500, 40, 1)]     // a tiny budget still throws one item
    [InlineData(0, 500, 40, 0)]
    [InlineData(10_000, 0, 40, 0)]
    public void Item_count_follows_the_budget_within_the_limits(int budget, int average, int max, int expected)
    {
        Assert.Equal(expected, SupplyPlanner.ItemCount(budget, average, max));
    }

    [Theory]
    [InlineData(10_001, 0.5f, 5_001)] // rounds up
    [InlineData(10_000, 1f, 10_000)]
    [InlineData(10_000, 5f, 10_000)]  // never more than the supply: the event must be winnable
    [InlineData(10_000, 0f, 0)]
    [InlineData(0, 0.5f, 0)]
    public void Needed_is_the_rounded_up_share_of_the_supply(int supply, float ratio, int expected)
    {
        Assert.Equal(expected, SupplyPlanner.Needed(supply, ratio));
    }
}
