namespace DeathReplay.Core.Tests;

public sealed class ClipTriggerTests
{
    [Fact]
    public void A_clip_spans_the_seconds_before_and_after_the_death()
    {
        var trigger = new ClipTrigger();
        trigger.Fire(100, 8, 2);

        Assert.Equal(92, trigger.Start);
        Assert.Equal(102, trigger.End);
        Assert.False(trigger.TryFinish(101.9, canRecord: true));
        Assert.True(trigger.TryFinish(102, canRecord: true));
        Assert.False(trigger.TryFinish(103, canRecord: true));
    }

    [Fact]
    public void A_clip_ends_early_when_the_level_goes_away()
    {
        var trigger = new ClipTrigger();
        trigger.Fire(100, 8, 2);

        Assert.True(trigger.TryFinish(100.5, canRecord: false));
    }

    [Fact]
    public void A_second_trigger_does_not_disturb_the_clip_in_progress()
    {
        var trigger = new ClipTrigger();
        trigger.Fire(100, 8, 2);

        Assert.False(trigger.Fire(101, 8, 2));
        Assert.Equal(102, trigger.End);
    }

    [Fact]
    public void Nothing_finishes_without_a_death()
    {
        Assert.False(new ClipTrigger().TryFinish(5, canRecord: false));
    }
}
