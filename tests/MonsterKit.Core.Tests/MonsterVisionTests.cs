using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterVisionTests
{
    // Typical numbers: far sight 12 m inside a 130 degree cone, 3 m all-round, crouching 0.6, crawling 0.3.
    private static bool See(float distance, float angle, bool clear = true, float factor = 1f)
    {
        return MonsterVision.CanSee(distance, angle, clear, 12f, 3f, 130f, factor);
    }

    [Fact]
    public void A_target_in_front_within_sight_range_is_seen()
    {
        Assert.True(See(10f, 20f));
    }

    [Fact]
    public void A_target_beyond_the_sight_range_is_not_seen()
    {
        Assert.False(See(13f, 0f));
    }

    [Fact]
    public void A_target_behind_an_obstacle_is_not_seen_at_any_distance()
    {
        Assert.False(See(1f, 0f, clear: false));
    }

    [Fact]
    public void A_target_outside_the_view_cone_is_not_seen_from_afar()
    {
        Assert.False(See(8f, 90f));
    }

    [Fact]
    public void A_target_right_behind_the_monster_is_noticed_when_very_close()
    {
        Assert.True(See(2.5f, 170f));
        Assert.False(See(3.5f, 170f));
    }

    [Fact]
    public void The_edge_of_the_view_cone_counts_as_inside()
    {
        Assert.True(See(8f, 65f));
        Assert.False(See(8f, 65.5f));
    }

    [Fact]
    public void A_sneaking_target_is_seen_from_less_far_away()
    {
        Assert.True(See(8f, 0f, factor: 1f));
        Assert.False(See(8f, 0f, factor: 0.6f)); // 7.2 m
        Assert.False(See(2.5f, 170f, factor: 0.6f)); // close range 1.8 m
    }

    [Fact]
    public void Stance_factors_pick_the_right_multiplier()
    {
        Assert.Equal(1f, MonsterVision.StanceFactor(false, false, 0.6f, 0.3f));
        Assert.Equal(0.6f, MonsterVision.StanceFactor(true, false, 0.6f, 0.3f));
        Assert.Equal(0.3f, MonsterVision.StanceFactor(false, true, 0.6f, 0.3f));
        Assert.Equal(0.3f, MonsterVision.StanceFactor(true, true, 0.6f, 0.3f));
    }

    [Fact]
    public void Nonsense_inputs_do_not_throw_and_see_nothing()
    {
        Assert.False(MonsterVision.CanSee(-1f, 0f, true, 12f, 3f, 130f));
        Assert.False(MonsterVision.CanSee(5f, 0f, true, 0f, 0f, 0f, -2f));
    }
}
