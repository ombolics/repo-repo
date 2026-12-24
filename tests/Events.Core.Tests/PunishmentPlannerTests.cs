using System.Linq;
using Events.Core;

namespace Events.Core.Tests;

public sealed class PunishmentPlannerTests
{
    [Theory]
    [InlineData(3, 0.5f, 0, 3)]
    [InlineData(3, 0.5f, 4, 5)]
    [InlineData(3, 1f, 100, PunishmentPlanner.MaxMonsters)] // hard cap
    [InlineData(0, 0f, 5, 0)]
    [InlineData(-4, 0f, 0, 0)]
    public void Monster_count_grows_with_the_run_and_is_capped(int baseCount, float perLevel, int levels, int expected)
    {
        Assert.Equal(expected, PunishmentPlanner.Plan(baseCount, perLevel, levels, 1f, seed: 1).Count);
    }

    [Fact]
    public void Spawns_are_staggered_in_order()
    {
        var plan = PunishmentPlanner.Plan(4, 0f, 0, 2f, seed: 1);

        Assert.Equal(new[] { 0f, 2f, 4f, 6f }, plan.Select(s => s.DelaySeconds));
    }

    [Fact]
    public void Early_levels_only_draw_the_mildest_pool()
    {
        var plan = PunishmentPlanner.Plan(12, 0f, 2, 1f, seed: 7);

        Assert.All(plan, s => Assert.Equal(1, s.Difficulty));
    }

    [Fact]
    public void Late_levels_reach_the_hardest_pool_and_stay_within_1_to_3()
    {
        var plan = PunishmentPlanner.Plan(12, 0f, 9, 1f, seed: 7);

        Assert.All(plan, s => Assert.InRange(s.Difficulty, 1, 3));
        Assert.Contains(plan, s => s.Difficulty == 3);
    }

    [Fact]
    public void A_negative_stagger_is_treated_as_zero()
    {
        var plan = PunishmentPlanner.Plan(3, 0f, 0, -5f, seed: 1);

        Assert.All(plan, s => Assert.Equal(0f, s.DelaySeconds));
    }
}
