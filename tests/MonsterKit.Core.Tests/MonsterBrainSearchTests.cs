using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterBrainSearchTests
{
    // Defaults: sight 12 m, lose 18 m, reach 2 m, chase memory 4 s, search 2.5 m/s for at most 8 s, idle pause 2 s (random 0).
    private static MonsterBrain NewBrain(MonsterBrainSettings? settings = null)
    {
        return new MonsterBrain(settings ?? new MonsterBrainSettings { ThrowEnabled = false }, new ScriptedRandom(0f));
    }

    private static MonsterBrain BrainChasing()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, 9f, true);
        Assert.Equal(MonsterState.Chase, brain.State);
        return brain;
    }

    private static MonsterTick Run(MonsterBrain brain, float seconds, float? distance, bool canSee, bool atDestination = false)
    {
        MonsterTick last = default;
        for (float t = 0f; t < seconds; t += 0.1f)
        {
            last = brain.Tick(0.1f, distance, true, canSee, atDestination);
        }

        return last;
    }

    [Fact]
    public void A_target_behind_a_wall_is_not_noticed_even_when_close()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, 5f, true, canSee: false);

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void A_wandering_monster_does_not_notice_a_target_it_cannot_see()
    {
        MonsterBrain brain = NewBrain();
        Run(brain, 2.1f, null, true); // into wander

        Assert.Equal(MonsterState.Wander, Run(brain, 1f, 5f, canSee: false).State);
    }

    [Fact]
    public void A_chase_goes_on_for_the_chase_memory_after_the_target_is_lost_from_sight()
    {
        MonsterBrain brain = BrainChasing();

        Assert.Equal(MonsterState.Chase, Run(brain, 3.5f, 9f, canSee: false).State);
        Assert.Equal(MonsterState.Search, Run(brain, 1f, 9f, canSee: false).State);
    }

    [Fact]
    public void Seeing_the_target_again_restarts_the_chase_memory()
    {
        MonsterBrain brain = BrainChasing();
        Run(brain, 3.5f, 9f, canSee: false);
        Run(brain, 0.2f, 9f, canSee: true);

        Assert.Equal(MonsterState.Chase, Run(brain, 3.5f, 9f, canSee: false).State);
    }

    [Fact]
    public void A_target_that_runs_beyond_the_lose_range_is_searched_for_not_forgotten_at_once()
    {
        MonsterBrain brain = BrainChasing();

        MonsterTick tick = brain.Tick(0.1f, 25f, true, canSee: true);

        Assert.Equal(MonsterState.Search, tick.State);
        Assert.True(tick.MoveSpeed > 0f);
    }

    [Fact]
    public void Searching_moves_at_the_search_speed_which_is_slower_than_a_chase()
    {
        var settings = new MonsterBrainSettings { ThrowEnabled = false };
        MonsterBrain brain = BrainChasing();

        MonsterTick tick = brain.Tick(0.1f, 25f, true, canSee: false);

        Assert.Equal(settings.SearchSpeed, tick.MoveSpeed);
        Assert.True(settings.SearchSpeed < settings.ChaseSpeed);
    }

    [Fact]
    public void A_search_ends_in_idle_when_the_last_known_position_is_reached()
    {
        MonsterBrain brain = BrainChasing();
        brain.Tick(0.1f, 25f, true, canSee: false);

        MonsterTick tick = brain.Tick(0.1f, 25f, true, canSee: false, atDestination: true);

        Assert.Equal(MonsterState.Idle, tick.State);
        Assert.Equal(0f, tick.MoveSpeed);
    }

    [Fact]
    public void A_search_gives_up_after_its_duration_even_without_arriving()
    {
        MonsterBrain brain = BrainChasing();
        brain.Tick(0.1f, 25f, true, canSee: false);

        Assert.Equal(MonsterState.Search, Run(brain, 7f, 25f, canSee: false).State);
        Assert.Equal(MonsterState.Idle, Run(brain, 1.5f, 25f, canSee: false).State);
    }

    [Fact]
    public void A_search_turns_back_into_a_chase_when_the_target_is_seen_again()
    {
        MonsterBrain brain = BrainChasing();
        brain.Tick(0.1f, 25f, true, canSee: false);

        MonsterTick tick = brain.Tick(0.1f, 10f, true, canSee: true);

        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void A_chase_that_reaches_the_last_known_position_with_nothing_there_stops_and_looks_around()
    {
        MonsterBrain brain = BrainChasing();

        MonsterTick tick = brain.Tick(0.1f, 9f, true, canSee: false, atDestination: true);

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void A_target_that_is_gone_ends_the_chase_in_idle()
    {
        MonsterBrain brain = BrainChasing();

        Assert.Equal(MonsterState.Idle, brain.Tick(0.1f, null, true, canSee: false).State);
    }

    [Fact]
    public void A_target_in_reach_behind_a_wall_is_not_punched()
    {
        MonsterBrain brain = BrainChasing();

        MonsterTick tick = brain.Tick(0.1f, 1.5f, true, canSee: false);

        Assert.False(tick.AttackStarted);
        Assert.Equal(MonsterState.Chase, tick.State);
    }

    [Fact]
    public void A_target_in_throwing_range_behind_a_wall_is_not_thrown_at()
    {
        var settings = new MonsterBrainSettings(); // throwing on
        MonsterBrain brain = NewBrain(settings);
        brain.Tick(0.1f, 11f, true); // chase starts, too far to throw

        MonsterTick tick = brain.Tick(0.1f, 7f, true, canSee: false);

        Assert.False(tick.ThrowStarted);
    }

    [Fact]
    public void The_chase_memory_can_be_set_to_zero_for_an_unforgiving_hunter_that_gives_up_at_once()
    {
        var settings = new MonsterBrainSettings { ThrowEnabled = false, ChaseMemory = 0f };
        MonsterBrain brain = NewBrain(settings);
        brain.Tick(0.1f, 9f, true);

        Assert.Equal(MonsterState.Search, brain.Tick(0.1f, 9f, true, canSee: false).State);
    }

    [Fact]
    public void A_dead_monster_never_searches()
    {
        MonsterBrain brain = BrainChasing();
        brain.Tick(0.1f, 25f, true, canSee: false);

        Assert.Equal(MonsterState.Dead, brain.Tick(0.1f, 25f, false).State);
        Assert.Equal(MonsterState.Dead, brain.Tick(5f, 9f, true, canSee: true).State);
    }
}
