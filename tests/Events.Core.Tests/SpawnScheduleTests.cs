using System.Linq;
using Events.Core;

namespace Events.Core.Tests;

public sealed class SpawnScheduleTests
{
    [Fact]
    public void Every_item_gets_a_time_inside_the_window_in_ascending_order()
    {
        float[] times = SpawnSchedule.Plan(40, 30f, seed: 1);

        Assert.Equal(40, times.Length);
        Assert.All(times, t => Assert.InRange(t, 0f, 29.999f));
        Assert.Equal(times.OrderBy(t => t), times);
    }

    [Fact]
    public void The_items_are_spread_over_the_whole_window_not_bunched_at_the_start()
    {
        float[] times = SpawnSchedule.Plan(30, 30f, seed: 2);

        // One slot per item: the i-th item is thrown during second i.
        for (int i = 0; i < times.Length; i++)
        {
            Assert.InRange(times[i], i, i + 1f);
        }
    }

    [Fact]
    public void The_same_seed_gives_the_same_schedule()
    {
        Assert.Equal(SpawnSchedule.Plan(10, 20f, seed: 3), SpawnSchedule.Plan(10, 20f, seed: 3));
    }

    [Theory]
    [InlineData(0, 10f)]
    [InlineData(-2, 10f)]
    public void No_items_means_an_empty_schedule(int count, float window)
    {
        Assert.Empty(SpawnSchedule.Plan(count, window, seed: 1));
    }

    [Fact]
    public void A_zero_window_throws_everything_at_once()
    {
        Assert.All(SpawnSchedule.Plan(5, 0f, seed: 1), t => Assert.Equal(0f, t));
    }

    [Theory]
    [InlineData(5f, 10f, 1f)]
    [InlineData(5f, 2.5f, 4f)] // weaker gravity: the same throw stays up longer
    [InlineData(5f, 0f, 0f)]
    [InlineData(-1f, 10f, 0f)]
    public void Air_time_is_up_and_down_at_the_given_gravity(float up, float gravity, float expected)
    {
        Assert.Equal(expected, SpawnSchedule.AirTime(up, gravity), precision: 3);
    }
}
