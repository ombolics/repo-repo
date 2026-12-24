using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

/// <summary>Noticing, hearing, backing off, being stunned and leaving.</summary>
public class MonsterBrainBehaviourTests
{
    private static MonsterBrain NewBrain(MonsterBrainSettings? settings = null, float random = 0f)
    {
        return new MonsterBrain(settings ?? new MonsterBrainSettings { ThrowEnabled = false }, new ScriptedRandom(random));
    }

    private static MonsterSenses Sees(float distance, float detectionTime = 0f)
    {
        return new MonsterSenses { IsAlive = true, TargetDistance = distance, CanSee = true, DetectionTime = detectionTime };
    }

    private static MonsterSenses Alone() => new MonsterSenses { IsAlive = true };

    private static MonsterTick Run(MonsterBrain brain, float seconds, MonsterSenses senses)
    {
        MonsterTick last = default;
        for (int i = 0; i < (int)System.Math.Round(seconds / 0.1f); i++)
        {
            last = brain.Tick(0.1f, senses);
        }

        return last;
    }

    // ---- detection delay

    [Fact]
    public void A_glimpse_shorter_than_the_detection_time_does_not_start_a_chase()
    {
        MonsterBrain brain = NewBrain();

        Run(brain, 0.8f, Sees(8f, detectionTime: 1f));

        Assert.Equal(MonsterState.Idle, brain.State);
    }

    [Fact]
    public void Staying_in_view_for_the_detection_time_starts_a_chase()
    {
        MonsterBrain brain = NewBrain();

        Run(brain, 1.2f, Sees(8f, detectionTime: 1f));

        Assert.Equal(MonsterState.Chase, brain.State);
    }

    [Fact]
    public void Hiding_lets_the_built_up_awareness_drain_again()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { ThrowEnabled = false, IdlePauseMin = 60f, IdlePauseMax = 60f });
        Run(brain, 0.8f, Sees(8f, detectionTime: 1f));
        Run(brain, 1f, Alone());

        Run(brain, 0.8f, Sees(8f, detectionTime: 1f));

        Assert.Equal(MonsterState.Idle, brain.State);
    }

    [Fact]
    public void A_searching_monster_needs_no_second_detection_delay_or_threat_pose()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { ThrowEnabled = false, NoticeDuration = 1f });
        Run(brain, 1.5f, Sees(8f));
        brain.Tick(0.1f, new MonsterSenses { IsAlive = true, TargetDistance = 30f });
        Assert.Equal(MonsterState.Search, brain.State);

        brain.Tick(0.1f, Sees(8f, detectionTime: 5f));

        Assert.Equal(MonsterState.Chase, brain.State);
    }

    // ---- notice

    [Fact]
    public void A_spotted_target_is_threatened_for_a_moment_before_the_chase()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { ThrowEnabled = false, NoticeDuration = 1f });

        MonsterTick first = brain.Tick(0.1f, Sees(8f));
        Assert.Equal(MonsterState.Notice, first.State);
        Assert.Equal(0f, first.MoveSpeed);

        Assert.Equal(MonsterState.Notice, Run(brain, 0.8f, Sees(8f)).State);
        Assert.Equal(MonsterState.Chase, Run(brain, 0.3f, Sees(8f)).State);
    }

    [Fact]
    public void Hiding_during_the_threat_pose_still_leads_to_a_chase_towards_the_last_seen_place()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { ThrowEnabled = false, NoticeDuration = 0.5f });
        brain.Tick(0.1f, Sees(8f));

        Run(brain, 0.7f, new MonsterSenses { IsAlive = true, TargetDistance = 8f });

        Assert.Equal(MonsterState.Chase, brain.State);
    }

    [Fact]
    public void The_threat_pose_ends_when_there_is_nobody_left()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { ThrowEnabled = false, NoticeDuration = 1f });
        brain.Tick(0.1f, Sees(8f));

        Assert.Equal(MonsterState.Idle, brain.Tick(0.1f, Alone()).State);
    }

    // ---- hearing

    [Fact]
    public void A_noise_makes_a_calm_monster_go_and_look()
    {
        MonsterBrain brain = NewBrain();

        MonsterTick tick = brain.Tick(0.1f, new MonsterSenses { IsAlive = true, HeardNoise = true, AtDestination = true });

        Assert.Equal(MonsterState.Investigate, tick.State);
        Assert.Equal(MonsterState.Investigate, brain.Tick(0.1f, Alone()).State);
        Assert.Equal(2.5f, brain.Tick(0.1f, Alone()).MoveSpeed);
    }

    [Fact]
    public void Arriving_at_the_noise_and_finding_nothing_ends_in_a_look_around_pause()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, new MonsterSenses { IsAlive = true, HeardNoise = true });

        MonsterTick tick = brain.Tick(0.1f, new MonsterSenses { IsAlive = true, AtDestination = true });

        Assert.Equal(MonsterState.Idle, tick.State);
    }

    [Fact]
    public void An_unreachable_noise_is_given_up_after_a_while()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { InvestigateDuration = 5f });
        brain.Tick(0.1f, new MonsterSenses { IsAlive = true, HeardNoise = true });

        Assert.Equal(MonsterState.Idle, Run(brain, 5.2f, Alone()).State);
    }

    [Fact]
    public void A_noise_does_not_distract_from_a_chase()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, Sees(8f));
        MonsterSenses senses = Sees(8f);
        senses.HeardNoise = true;

        Assert.Equal(MonsterState.Chase, brain.Tick(0.1f, senses).State);
    }

    // ---- backing away

    private static MonsterBrain BrainAfterPunch(float backAwayChance, bool throwEnabled = true)
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { BackAwayChance = backAwayChance, ThrowEnabled = throwEnabled });
        Assert.True(brain.Tick(0.1f, Sees(1.5f)).AttackStarted);
        brain.AttackDuration = 1f;
        Run(brain, 1.1f, Sees(1.5f));
        return brain;
    }

    [Fact]
    public void After_a_punch_it_may_back_off_from_a_close_target_and_then_throws()
    {
        MonsterBrain brain = BrainAfterPunch(backAwayChance: 1f);

        MonsterTick retreat = brain.Tick(0.1f, Sees(2.5f));
        Assert.Equal(MonsterState.BackAway, retreat.State);
        Assert.Equal(3f, retreat.MoveSpeed);

        MonsterTick thrown = brain.Tick(0.1f, Sees(4.5f));
        Assert.Equal(MonsterState.Throw, thrown.State);
        Assert.True(thrown.ThrowStarted);
    }

    [Fact]
    public void A_cornered_monster_stops_backing_off()
    {
        MonsterBrain brain = BrainAfterPunch(backAwayChance: 1f);
        brain.Tick(0.1f, Sees(2.5f));
        MonsterSenses cornered = Sees(2.5f);
        cornered.AtDestination = true;

        Assert.Equal(MonsterState.Chase, brain.Tick(0.1f, cornered).State);
    }

    [Fact]
    public void Backing_off_gives_up_after_its_time_is_over()
    {
        MonsterBrain brain = BrainAfterPunch(backAwayChance: 1f);
        brain.Tick(0.1f, Sees(2.5f));

        Assert.NotEqual(MonsterState.BackAway, Run(brain, 2.7f, Sees(2.5f)).State);
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(1f, false)]
    public void It_never_backs_off_without_the_chance_or_without_a_throw(float chance, bool throwEnabled)
    {
        MonsterBrain brain = BrainAfterPunch(chance, throwEnabled);

        Assert.Equal(MonsterState.Chase, brain.Tick(0.1f, Sees(2.5f)).State);
    }

    // ---- stun

    [Fact]
    public void A_stun_interrupts_a_punch_before_it_lands()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, Sees(1.5f));
        brain.AttackDuration = 1f;

        brain.Stun(2f);
        MonsterTick first = brain.Tick(0.1f, Sees(1.5f));

        Assert.Equal(MonsterState.Stunned, first.State);
        Assert.True(first.StateChanged);
        Assert.Equal(0f, first.MoveSpeed);
        for (int i = 0; i < 17; i++)
        {
            Assert.False(brain.Tick(0.1f, Sees(1.5f)).PunchLanded);
        }
    }

    [Fact]
    public void It_goes_after_a_visible_target_when_the_stun_is_over()
    {
        MonsterBrain brain = NewBrain();
        brain.Stun(1f);

        Assert.Equal(MonsterState.Chase, Run(brain, 1.2f, Sees(8f)).State);
    }

    [Fact]
    public void It_searches_when_the_stun_is_over_and_nobody_is_in_view()
    {
        MonsterBrain brain = NewBrain();
        brain.Stun(1f);

        Assert.Equal(MonsterState.Search, Run(brain, 1.1f, Alone()).State);
    }

    [Fact]
    public void A_shorter_second_stun_does_not_cut_the_first_one_short()
    {
        MonsterBrain brain = NewBrain();
        brain.Stun(3f);
        brain.Stun(0.5f);

        Assert.Equal(MonsterState.Stunned, Run(brain, 2f, Alone()).State);
    }

    [Fact]
    public void A_dead_monster_cannot_be_stunned()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, null, isAlive: false);

        brain.Stun(5f);

        Assert.Equal(MonsterState.Dead, brain.Tick(0.1f, null, isAlive: false).State);
    }

    // ---- leaving

    [Fact]
    public void A_calm_monster_leaves_when_told_to_and_disappears_once_unobserved()
    {
        MonsterBrain brain = NewBrain();
        var senses = new MonsterSenses { IsAlive = true, ShouldLeave = true };

        MonsterTick leaving = brain.Tick(0.1f, senses);
        Assert.Equal(MonsterState.Leave, leaving.State);
        Assert.False(leaving.Despawn);
        Assert.False(brain.Tick(0.1f, senses).Despawn);

        senses.Unobserved = true;
        Assert.True(brain.Tick(0.1f, senses).Despawn);
    }

    [Fact]
    public void A_watched_monster_disappears_anyway_when_its_leaving_time_is_over()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { LeaveDuration = 2f });
        var senses = new MonsterSenses { IsAlive = true, ShouldLeave = true };
        brain.Tick(0.1f, senses);

        Assert.True(Run(brain, 2.2f, senses).Despawn);
    }

    [Fact]
    public void A_monster_that_does_not_leave_for_good_stays_in_the_level_and_calms_down_where_it_went()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { LeavesForGood = false });
        var senses = new MonsterSenses { IsAlive = true, ShouldLeave = true };
        Assert.Equal(MonsterState.Leave, brain.Tick(0.1f, senses).State);

        senses.ShouldLeave = false;
        senses.Unobserved = true;
        MonsterTick walking = brain.Tick(0.1f, senses);
        Assert.Equal(MonsterState.Leave, walking.State);
        Assert.False(walking.Despawn);

        senses.AtDestination = true;
        MonsterTick arrived = brain.Tick(0.1f, senses);
        Assert.Equal(MonsterState.Idle, arrived.State);
        Assert.False(arrived.Despawn);
    }

    [Fact]
    public void A_monster_that_cannot_get_where_it_was_sent_gives_up_after_a_while()
    {
        MonsterBrain brain = NewBrain(new MonsterBrainSettings { LeavesForGood = false, LeaveDuration = 2f });
        var senses = new MonsterSenses { IsAlive = true, ShouldLeave = true };
        brain.Tick(0.1f, senses);
        senses.ShouldLeave = false;

        Assert.Equal(MonsterState.Leave, brain.Tick(1.5f, senses).State);
        MonsterTick last = brain.Tick(0.6f, senses);

        Assert.Equal(MonsterState.Idle, last.State);
        Assert.False(last.Despawn);
    }

    [Fact]
    public void A_fighting_monster_does_not_leave_before_the_fight_is_over()
    {
        MonsterBrain brain = NewBrain();
        brain.Tick(0.1f, Sees(8f));
        MonsterSenses senses = Sees(8f);
        senses.ShouldLeave = true;

        Assert.Equal(MonsterState.Chase, brain.Tick(0.1f, senses).State);
    }
}
