using System.Linq;
using Events.Core;

namespace Events.Core.Tests;

public sealed class LaunchPlannerTests
{
    private const float G = LaunchPlanner.DefaultGravity;

    [Fact]
    public void Every_item_lands_inside_the_requested_ring()
    {
        var launches = LaunchPlanner.Plan(200, 4f, 14f, 9f, seed: 1);

        Assert.Equal(200, launches.Count);
        Assert.All(launches, l => Assert.InRange(l.LandingDistance(G), 3.99f, 14.01f));
    }

    [Fact]
    public void Every_item_is_thrown_upwards_at_the_requested_speed()
    {
        var launches = LaunchPlanner.Plan(20, 2f, 8f, 7f, seed: 2);

        Assert.All(launches, l => Assert.Equal(7f, l.Vy));
    }

    [Fact]
    public void The_same_seed_gives_the_same_throw_and_another_seed_a_different_one()
    {
        var a = LaunchPlanner.Plan(10, 2f, 8f, 7f, seed: 5);
        var b = LaunchPlanner.Plan(10, 2f, 8f, 7f, seed: 5);
        var c = LaunchPlanner.Plan(10, 2f, 8f, 7f, seed: 6);

        Assert.Equal(a.Select(l => l.Vx), b.Select(l => l.Vx));
        Assert.NotEqual(a.Select(l => l.Vx), c.Select(l => l.Vx));
    }

    [Fact]
    public void The_throw_covers_all_directions_not_just_one_side()
    {
        var launches = LaunchPlanner.Plan(24, 4f, 12f, 9f, seed: 3);

        Assert.Contains(launches, l => l.Vx > 0);
        Assert.Contains(launches, l => l.Vx < 0);
        Assert.Contains(launches, l => l.Vz > 0);
        Assert.Contains(launches, l => l.Vz < 0);
    }

    [Fact]
    public void Landing_spots_are_spread_over_the_ring_area_not_bunched_at_the_inner_edge()
    {
        var launches = LaunchPlanner.Plan(2000, 0f, 10f, 9f, seed: 4);

        // Half of the area of a disc lies beyond radius R / sqrt(2) = 7.07: expect about half of the items out there.
        double outerShare = launches.Count(l => l.LandingDistance(G) > 7.07f) / 2000.0;
        Assert.InRange(outerShare, 0.45, 0.55);
    }

    [Fact]
    public void Weaker_gravity_still_lands_every_item_inside_the_ring()
    {
        float lowG = G * 0.3f;
        var launches = LaunchPlanner.Plan(100, 4f, 20f, 5f, seed: 8, gravity: lowG);

        Assert.All(launches, l => Assert.InRange(l.LandingDistance(lowG), 3.99f, 20.01f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void No_items_means_no_launches(int count)
    {
        Assert.Empty(LaunchPlanner.Plan(count, 2f, 8f, 7f, seed: 1));
    }

    [Fact]
    public void A_swapped_or_negative_radius_range_is_repaired_instead_of_throwing()
    {
        var launches = LaunchPlanner.Plan(10, -5f, -2f, 0f, seed: 1);

        Assert.Equal(10, launches.Count);
        Assert.All(launches, l => Assert.True(l.Vy > 0f));
    }
}
