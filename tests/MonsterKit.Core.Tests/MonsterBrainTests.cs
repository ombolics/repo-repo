using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterBrainTests
{
    // Defaults used below: sight 12, lose 18, reach 2, idle pause 2..5 s, wander 8..16 s, repath 3..6 s, cooldown 1.5 s, punch at 50 %.
    // ScriptedRandom(0) always picks the minimum of a range, so the first idle pause is 2 s.
    // Throwing is off here so that these tests are about walking and punching; MonsterBrainThrowTests covers the throw.
    private static MonsterBrain NewBrain(MonsterBrainSettings? settings = null, float random = 0f)
    {
        return new MonsterBrain(settings ?? new MonsterBrainSettings { ThrowEnabled = false }, new ScriptedRandom(random));
    }

    private static MonsterTick TickFor(MonsterBrain brain, float seconds, float? distance = null, bool alive = true, float step = 0.1f)
    {
        MonsterTick last = default;
        float remaining = seconds;
        while (remaining > 0f)
        {
            float dt = System.Math.Min(step, remaining);
            last = brain.Tick(dt, distance, alive);
            remaining -= dt;
        }

        return last;
    }

    private static bool AnyPunch(MonsterBrain brain, float seconds, float? distance)
    {
        bool landed = false;
        for (float t = 0f; t < seconds; t += 0.05f)
        {
            landed |= brain.Tick(0.05f, distance, true).PunchLanded;
        }

        return landed;
    }

    private static MonsterBrain BrainInAttack(MonsterBrainSettings? settings = null, float attackDuration = 1f)
    {
        MonsterBrain brain = NewBrain(settings);
        MonsterTick tick = brain.Tick(0.1f, 1f, true);
        Assert.True(tick.AttackStarted);
        brain.AttackDuration = attackDuration;
        return brain;
    }

    [Fact]
    public void A_new_monster_starts_idle_and_stands_still()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, null, true);

        Assert.Equal(MonsterState.Idle, tick.State);
        Assert.Equal(0f, tick.MoveSpeed);
        Assert.False(tick.StateChanged);
    }

    [Fact]
    public void Idle_turns_into_wander_only_after_the_random_pause()
    {
        MonsterBrain brain = NewBrain(random: 0f);

        Assert.Equal(MonsterState.Idle, TickFor(brain, 1.9f).State);
        MonsterTick tick = TickFor(brain, 0.3f);

        Assert.Equal(MonsterState.Wander, tick.State);
    }

    [Fact]
    public void A_longer_random_pause_keeps_the_monster_idle_longer()
    {
        MonsterBrain brain = NewBrain(random: 0.999f);

        Assert.Equal(MonsterState.Idle, TickFor(brain, 4.5f).State);
        Assert.Equal(MonsterState.Wander, TickFor(brain, 1f).State);
    }

    [Fact]
    public void Entering_wander_asks_for_a_destination_and_moves_at_wander_speed()
    {
        MonsterBrain brain = NewBrain();
        TickFor(brain, 1.9f);

        MonsterTick tick = brain.Tick(0.3f, null, true);

        Assert.True(tick.StateChanged);
        Assert.True(tick.NewWanderDestination);
        Assert.Equal(new MonsterBrainSettings().WanderSpeed, tick.MoveSpeed);
    }

    [Fact]
    public void Wander_asks_for_a_new_destination_at_every_repath_interval()
    {
        MonsterBrain brain = NewBrain(random: 0f); // repath every 3 s
        TickFor(brain, 2.1f); // into wander

        int requests = 0;
        for (int i = 0; i < 90; i++) // stops early when the 8 s stroll ends
        {
            MonsterTick tick = brain.Tick(0.1f, null, true);
            if (tick.State != MonsterState.Wander)
            {
                break;
            }

            if (tick.NewWanderDestination)
            {
                requests++;
            }
        }

        Assert.Equal(2, requests); // after about 3 s and 6 s; the stroll itself ends at 8 s
    }

    [Fact]
    public void Wander_ends_in_idle_after_its_duration()
    {
        MonsterBrain brain = NewBrain(random: 0f); // wander lasts 8 s
        TickFor(brain, 2.1f);

        Assert.Equal(MonsterState.Wander, TickFor(brain, 7.5f).State);
        Assert.Equal(MonsterState.Idle, TickFor(brain, 1f).State);
    }

    [Fact]
    public void A_target_inside_sight_range_starts_a_chase_from_idle()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, 11f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
        Assert.True(tick.StateChanged);
        Assert.Equal(new MonsterBrainSettings().ChaseSpeed, tick.MoveSpeed);
    }

    [Fact]
    public void A_target_inside_sight_range_interrupts_a_wander()
    {
        MonsterBrain brain = NewBrain();
        TickFor(brain, 2.1f);

        MonsterTick tick = brain.Tick(0.1f, 10f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void A_target_outside_sight_range_does_not_start_a_chase()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, 13f, true);

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void A_chase_is_kept_between_the_sight_and_lose_ranges()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 11f, true);

        MonsterTick tick = brain.Tick(0.1f, 15f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void A_chase_turns_into_a_search_beyond_the_lose_range()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 11f, true);

        MonsterTick tick = brain.Tick(0.1f, 19f, true);

        Assert.Equal(MonsterState.Search, tick.State);
    }

    [Fact]
    public void A_chase_ends_in_idle_when_the_target_disappears()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 11f, true);

        MonsterTick tick = brain.Tick(0.1f, null, true);

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void A_target_hovering_around_the_sight_range_does_not_make_the_chase_flicker()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 11.9f, true);

        for (int i = 0; i < 20; i++)
        {
            float distance = i % 2 == 0 ? 12.5f : 11.5f;
            Assert.Equal(MonsterState.Chase, brain.Tick(0.05f, distance, true).State);
        }
    }

    [Fact]
    public void Lose_range_below_sight_range_is_raised_to_the_sight_range()
    {
        var settings = new MonsterBrainSettings { SightRange = 12f, LoseSightRange = 5f };
        MonsterBrain brain = NewBrain(settings);
        brain.Tick(0.1f, 11f, true);

        MonsterTick tick = brain.Tick(0.1f, 11.5f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void A_target_inside_reach_starts_an_attack_and_reports_it_once()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick first = brain.Tick(0.1f, 1.5f, true);
        MonsterTick second = brain.Tick(0.1f, 1.5f, true);

        Assert.Equal(MonsterState.Attack, first.State);
        Assert.True(first.AttackStarted);
        Assert.Equal(0f, first.MoveSpeed);
        Assert.False(second.AttackStarted);
    }

    [Fact]
    public void A_target_just_outside_reach_is_chased_not_attacked()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, 2.5f, true);

        Assert.Equal(MonsterState.Chase, tick.State);
        Assert.False(tick.AttackStarted);
    }

    [Fact]
    public void The_punch_lands_at_the_configured_fraction_of_the_attack()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f); // punch at 0.5 s

        Assert.False(TickFor(brain, 0.4f, 1.5f).PunchLanded);

        bool landed = false;
        for (int i = 0; i < 3; i++)
        {
            landed |= brain.Tick(0.05f, 1.5f, true).PunchLanded;
        }

        Assert.True(landed);
    }

    [Fact]
    public void The_punch_moment_follows_the_attack_duration_set_after_the_attack_started()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 2f); // punch at 1.0 s

        Assert.False(AnyPunch(brain, 0.8f, 1.5f));
        Assert.True(AnyPunch(brain, 0.3f, 1.5f));
    }

    [Fact]
    public void The_punch_lands_exactly_once_per_attack()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        int landed = 0;
        for (int i = 0; i < 30; i++)
        {
            if (brain.Tick(0.05f, 1.5f, true).PunchLanded)
            {
                landed++;
            }
        }

        Assert.Equal(1, landed);
    }

    [Fact]
    public void The_punch_misses_when_the_target_has_left_reach_by_then()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        int landed = 0;
        for (int i = 0; i < 25; i++)
        {
            if (brain.Tick(0.05f, 4f, true).PunchLanded)
            {
                landed++;
            }
        }

        Assert.Equal(0, landed);
    }

    [Fact]
    public void The_punch_misses_when_the_target_is_gone()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        MonsterTick last = TickFor(brain, 0.6f, null, step: 0.05f);

        Assert.False(last.PunchLanded);
    }

    [Fact]
    public void A_punch_that_the_frame_skips_over_still_lands()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        MonsterTick tick = brain.Tick(0.9f, 1.5f, true); // jumps over the 0.5 s punch moment and nearly to the end

        Assert.True(tick.PunchLanded);
    }

    [Fact]
    public void An_attack_ends_back_in_chase_when_the_target_is_still_around()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        MonsterTick tick = TickFor(brain, 1.1f, 5f, step: 0.05f);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void An_attack_ends_in_idle_when_the_target_is_gone()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        MonsterTick tick = TickFor(brain, 1.1f, null, step: 0.05f);

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void The_next_attack_waits_for_the_cooldown()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f); // cooldown 1.5 s after the attack ends
        TickFor(brain, 1.0f, 1.5f, step: 0.05f);

        // Attack over, target still in reach: standing and facing it, but no new punch yet.
        MonsterTick waiting = TickFor(brain, 1.0f, 1.5f, step: 0.05f);
        Assert.Equal(MonsterState.Chase, waiting.State);
        Assert.Equal(0f, waiting.MoveSpeed);
        Assert.False(waiting.AttackStarted);

        bool started = false;
        for (int i = 0; i < 15; i++)
        {
            started |= brain.Tick(0.05f, 1.5f, true).AttackStarted;
        }

        Assert.True(started);
    }

    [Fact]
    public void A_dead_monster_is_dead_and_still()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, 1f, false);

        Assert.Equal(MonsterState.Dead, tick.State);
        Assert.True(tick.StateChanged);
        Assert.Equal(0f, tick.MoveSpeed);
        Assert.False(tick.AttackStarted);
        Assert.False(tick.PunchLanded);
    }

    [Fact]
    public void Death_in_the_middle_of_an_attack_cancels_the_punch()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);
        TickFor(brain, 0.3f, 1.5f, step: 0.05f);

        Assert.Equal(MonsterState.Dead, brain.Tick(0.05f, 1.5f, false).State);

        int landed = 0;
        for (int i = 0; i < 40; i++)
        {
            if (brain.Tick(0.05f, 1.5f, true).PunchLanded)
            {
                landed++;
            }
        }

        Assert.Equal(0, landed);
    }

    [Fact]
    public void Dead_is_terminal_even_if_the_monster_is_reported_alive_again()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 1f, false);

        MonsterTick tick = brain.Tick(5f, 1f, true);

        Assert.Equal(MonsterState.Dead, tick.State);
        Assert.False(tick.StateChanged);
        Assert.Equal(0f, tick.MoveSpeed);
    }

    [Fact]
    public void Negative_or_zero_time_steps_change_nothing()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(-1f, null, true);

        Assert.Equal(MonsterState.Idle, tick.State);
        Assert.Equal(MonsterState.Idle, TickFor(brain, 1.9f).State);
    }

    [Fact]
    public void An_attack_duration_of_zero_is_ignored()
    {
        MonsterBrain brain = BrainInAttack(attackDuration: 1f);

        brain.AttackDuration = 0f;

        Assert.Equal(1f, brain.AttackDuration);
    }

    [Fact]
    public void The_same_random_script_gives_the_same_behaviour()
    {
        MonsterTick a = TickFor(NewBrain(random: 0.5f), 12f);
        MonsterTick b = TickFor(NewBrain(random: 0.5f), 12f);

        Assert.Equal(a.State, b.State);
        Assert.Equal(a.MoveSpeed, b.MoveSpeed);
    }
}
