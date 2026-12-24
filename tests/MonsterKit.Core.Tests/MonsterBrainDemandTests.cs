using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterBrainDemandTests
{
    // Defaults used below: reach 2, demand range 3, escape range 8 for 2 s, content for 45 s.
    private static MonsterBrain NewBrain()
    {
        return new MonsterBrain(new MonsterBrainSettings { DemandEnabled = true }, new ScriptedRandom(0f));
    }

    private static MonsterTick Tick(MonsterBrain brain, float? distance, DemandVerdict verdict = DemandVerdict.Pending, float dt = 0.1f)
    {
        return brain.Tick(dt, new MonsterSenses { IsAlive = true, CanSee = true, TargetDistance = distance, DemandVerdict = verdict });
    }

    [Fact]
    public void It_walks_up_and_demands_instead_of_attacking_or_throwing()
    {
        MonsterBrain brain = NewBrain();

        Assert.Equal(MonsterState.Chase, Tick(brain, 6f).State);
        Assert.Equal(MonsterState.Demand, Tick(brain, 2.5f).State);
        for (int i = 0; i < 300; i++)
        {
            MonsterTick tick = Tick(brain, 1f);
            Assert.Equal(MonsterState.Demand, tick.State);
            Assert.Equal(0f, tick.MoveSpeed);
        }

        Assert.True(brain.IsLockedOn);
    }

    [Fact]
    public void A_refused_demand_ends_in_an_attack_on_the_same_target()
    {
        MonsterBrain brain = NewBrain();
        Tick(brain, 1f);

        Assert.True(Tick(brain, 1f, DemandVerdict.Refused).AttackStarted);
        Assert.True(brain.IsAngry);
        Assert.True(brain.IsLockedOn);
    }

    [Fact]
    public void A_met_demand_buys_peace_for_a_while()
    {
        MonsterBrain brain = NewBrain();
        Tick(brain, 1f);

        Assert.Equal(MonsterState.Wander, Tick(brain, 1f, DemandVerdict.Met).State);
        Assert.False(brain.IsLockedOn);
        for (float t = 0f; t < 44f; t += 0.1f)
        {
            Assert.Contains(Tick(brain, 1f).State, new[] { MonsterState.Wander, MonsterState.Idle });
        }

        Tick(brain, 1f, dt: 2f);
        Assert.Equal(MonsterState.Demand, Tick(brain, 1f).State);
    }

    [Fact]
    public void Running_away_counts_as_refusing_but_a_step_back_does_not()
    {
        MonsterBrain brain = NewBrain();
        Tick(brain, 1f);

        Tick(brain, 9f, dt: 1.5f);
        Assert.Equal(MonsterState.Demand, Tick(brain, 5f).State);

        Tick(brain, 9f, dt: 1.5f);
        Tick(brain, 9f, dt: 1f);
        Assert.True(brain.IsAngry);
    }

    [Fact]
    public void It_calms_down_when_its_target_is_gone()
    {
        MonsterBrain brain = NewBrain();
        Tick(brain, 1f);
        Tick(brain, 9f, DemandVerdict.Refused);

        // A throw that has already begun is finished first.
        for (int i = 0; i < 15; i++)
        {
            Tick(brain, null);
        }

        Assert.Equal(MonsterState.Idle, brain.State);
        Assert.False(brain.IsLockedOn);
    }

    [Fact]
    public void A_target_that_vanishes_during_the_demand_ends_it()
    {
        MonsterBrain brain = NewBrain();
        Tick(brain, 1f);

        Assert.Equal(MonsterState.Idle, Tick(brain, null).State);
    }
}
