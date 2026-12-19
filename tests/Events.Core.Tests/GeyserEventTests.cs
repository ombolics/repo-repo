using Events.Core;

namespace Events.Core.Tests;

public sealed class GeyserEventTests
{
    private static GeyserEvent Started(int supply = 10_000, int needed = 5_000, float duration = 30f, float grace = 1f)
    {
        var e = new GeyserEvent(duration, grace);
        e.Start(supply, needed);
        return e;
    }

    [Fact]
    public void A_new_event_is_idle_and_ignores_input()
    {
        var e = new GeyserEvent(30f, 1f);
        e.Tick(5f);
        e.ReportCaught(9_999);

        Assert.Equal(GeyserPhase.Idle, e.Phase);
        Assert.Equal(0, e.Caught);
    }

    [Fact]
    public void Starting_runs_the_countdown_with_the_given_numbers()
    {
        var e = Started();

        Assert.Equal(GeyserPhase.Running, e.Phase);
        Assert.Equal(10_000, e.Supply);
        Assert.Equal(5_000, e.Needed);
        Assert.Equal(30f, e.TimeLeft);
    }

    [Fact]
    public void Reaching_the_needed_value_wins_immediately()
    {
        var e = Started();
        e.ReportCaught(4_900);
        Assert.Equal(GeyserPhase.Running, e.Phase);

        e.ReportCaught(5_000);
        Assert.Equal(GeyserPhase.Succeeded, e.Phase);
    }

    [Fact]
    public void A_win_is_latched_even_if_the_caught_value_drops_later()
    {
        var e = Started();
        e.ReportCaught(6_000);
        e.ReportCaught(0);

        Assert.Equal(GeyserPhase.Succeeded, e.Phase);
        Assert.Equal(6_000, e.Caught);
    }

    [Fact]
    public void Running_out_of_time_enters_the_grace_period_before_failing()
    {
        var e = Started(duration: 10f, grace: 1f);
        e.Tick(10f);
        Assert.Equal(GeyserPhase.Grace, e.Phase);
        Assert.Equal(0f, e.TimeLeft);

        e.Tick(0.5f);
        Assert.Equal(GeyserPhase.Grace, e.Phase);

        e.Tick(0.6f);
        Assert.Equal(GeyserPhase.Failed, e.Phase);
    }

    [Fact]
    public void A_catch_reported_during_the_grace_period_still_wins()
    {
        var e = Started(duration: 10f, grace: 1f);
        e.Tick(10.2f);
        e.ReportCaught(5_000);

        Assert.Equal(GeyserPhase.Succeeded, e.Phase);
    }

    [Fact]
    public void Without_grace_the_event_fails_the_moment_time_is_up()
    {
        var e = Started(duration: 10f, grace: 0f);
        e.Tick(10f);

        Assert.Equal(GeyserPhase.Failed, e.Phase);
    }

    [Fact]
    public void A_big_time_step_cannot_skip_the_grace_period()
    {
        var e = Started(duration: 10f, grace: 1f);
        e.Tick(100f);

        Assert.Equal(GeyserPhase.Grace, e.Phase);
    }

    [Fact]
    public void Nothing_to_catch_counts_as_a_win()
    {
        var e = Started(supply: 0, needed: 0);

        Assert.Equal(GeyserPhase.Succeeded, e.Phase);
    }

    [Fact]
    public void Abort_ends_a_running_event_without_outcome_and_never_overrides_a_result()
    {
        var running = Started();
        running.Abort();
        Assert.Equal(GeyserPhase.Aborted, running.Phase);

        var won = Started();
        won.ReportCaught(5_000);
        won.Abort();
        Assert.Equal(GeyserPhase.Succeeded, won.Phase);
    }

    [Fact]
    public void A_finished_event_ignores_time_reports_and_a_second_start()
    {
        var e = Started(duration: 10f, grace: 0f);
        e.Tick(10f);
        e.ReportCaught(99_999);
        e.Start(1, 1);

        Assert.Equal(GeyserPhase.Failed, e.Phase);
        Assert.Equal(0, e.Caught);
        Assert.Equal(10_000, e.Supply);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void Invalid_time_steps_are_ignored(float step)
    {
        var e = Started();
        e.Tick(step);

        Assert.Equal(30f, e.TimeLeft);
    }
}
