using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterBrainThrowTests
{
    // Defaults: throw between 4 and 10 m, 6 s cooldown, release at 50 % of the clip; reach 2 m, sight 12 m, lose 18 m.
    private static MonsterBrain NewBrain(MonsterBrainSettings? settings = null)
    {
        return new MonsterBrain(settings ?? new MonsterBrainSettings(), new ScriptedRandom(0f));
    }

    private static MonsterBrain BrainInThrow(float throwDuration = 1f, MonsterBrainSettings? settings = null)
    {
        MonsterBrain brain = NewBrain(settings);
        MonsterTick tick = brain.Tick(0.1f, 7f, true);
        Assert.True(tick.ThrowStarted);
        brain.ThrowDuration = throwDuration;
        return brain;
    }

    private static bool AnyRelease(MonsterBrain brain, float seconds, float? distance)
    {
        bool released = false;
        for (float t = 0f; t < seconds; t += 0.05f)
        {
            released |= brain.Tick(0.05f, distance, true).ThrowReleased;
        }

        return released;
    }

    [Fact]
    public void A_chased_target_at_throwing_distance_gets_something_thrown_at_it()
    {
        MonsterTick tick = NewBrain().Tick(0.1f, 7f, true);

        Assert.Equal(MonsterState.Throw, tick.State);
        Assert.True(tick.ThrowStarted);
        Assert.Equal(0f, tick.MoveSpeed);
    }

    [Fact]
    public void A_target_closer_than_the_minimum_throwing_range_is_not_thrown_at()
    {
        MonsterTick tick = NewBrain().Tick(0.1f, 3f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
        Assert.False(tick.ThrowStarted);
    }

    [Fact]
    public void A_target_beyond_the_maximum_throwing_range_is_chased_not_thrown_at()
    {
        MonsterTick tick = NewBrain().Tick(0.1f, 11f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
        Assert.False(tick.ThrowStarted);
    }

    [Fact]
    public void A_target_in_reach_is_punched_not_thrown_at()
    {
        MonsterTick tick = NewBrain().Tick(0.1f, 1.5f, true);

        Assert.True(tick.AttackStarted);
        Assert.False(tick.ThrowStarted);
    }

    [Fact]
    public void Throwing_can_be_switched_off()
    {
        MonsterTick tick = NewBrain(new MonsterBrainSettings { ThrowEnabled = false }).Tick(0.1f, 7f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void The_throw_is_released_at_the_configured_fraction_of_the_throw()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f); // release at 0.5 s

        Assert.False(AnyRelease(brain, 0.4f, 7f));
        Assert.True(AnyRelease(brain, 0.2f, 7f));
    }

    [Fact]
    public void The_throw_is_released_exactly_once()
    {
        MonsterBrain brain = BrainInThrow();

        int released = 0;
        for (int i = 0; i < 40; i++)
        {
            if (brain.Tick(0.05f, 7f, true).ThrowReleased)
            {
                released++;
            }
        }

        Assert.Equal(1, released);
    }

    [Fact]
    public void Nothing_is_released_when_the_target_is_gone_by_then()
    {
        MonsterBrain brain = BrainInThrow();

        Assert.False(AnyRelease(brain, 1.2f, null));
    }

    [Fact]
    public void A_throw_that_the_frame_skips_over_is_still_released()
    {
        MonsterBrain brain = BrainInThrow();

        Assert.True(brain.Tick(0.9f, 7f, true).ThrowReleased);
    }

    [Fact]
    public void The_monster_stays_in_the_throw_state_while_the_throw_animation_runs()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f);

        MonsterTick tick = brain.Tick(0.5f, 7f, true);

        Assert.Equal(MonsterState.Throw, tick.State);
        Assert.Equal(0f, tick.MoveSpeed);
    }

    [Fact]
    public void After_the_throw_it_chases_again_and_waits_for_the_cooldown_before_throwing_again()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f); // cooldown 6 s after the throw ends
        for (int i = 0; i < 22; i++)
        {
            brain.Tick(0.05f, 7f, true);
        }

        Assert.Equal(MonsterState.Chase, brain.State);

        bool startedEarly = false;
        for (int i = 0; i < 100; i++) // 5 s
        {
            startedEarly |= brain.Tick(0.05f, 7f, true).ThrowStarted;
        }

        Assert.False(startedEarly);

        bool startedLater = false;
        for (int i = 0; i < 40; i++) // another 2 s: the 6 s are over
        {
            startedLater |= brain.Tick(0.05f, 7f, true).ThrowStarted;
        }

        Assert.True(startedLater);
    }

    [Fact]
    public void A_throw_ends_in_idle_when_the_target_is_gone()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f);

        MonsterTick last = default;
        for (int i = 0; i < 25; i++)
        {
            last = brain.Tick(0.05f, null, true);
        }

        Assert.Equal(MonsterState.Idle, last.State);
    }

    [Fact]
    public void Death_in_the_middle_of_a_throw_cancels_the_release()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f);
        brain.Tick(0.2f, 7f, true);

        Assert.Equal(MonsterState.Dead, brain.Tick(0.05f, 7f, false).State);
        Assert.False(AnyRelease(brain, 1.5f, 7f));
    }

    [Fact]
    public void A_throw_duration_of_zero_is_ignored()
    {
        MonsterBrain brain = BrainInThrow(throwDuration: 1f);

        brain.ThrowDuration = 0f;

        Assert.Equal(1f, brain.ThrowDuration);
    }

    [Fact]
    public void A_throw_range_inside_reach_never_throws_at_a_target_the_monster_would_punch()
    {
        var settings = new MonsterBrainSettings { ThrowMinRange = 0f };

        MonsterTick tick = NewBrain(settings).Tick(0.1f, 1.5f, true);

        Assert.True(tick.AttackStarted);
        Assert.False(tick.ThrowStarted);
    }
}
