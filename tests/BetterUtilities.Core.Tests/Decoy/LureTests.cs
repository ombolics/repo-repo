using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Tests.Decoy;

public sealed class LureTests
{
    private const float LongAgo = 100f;

    [Theory]
    [InlineData("Idle")]
    [InlineData("Roam")]
    [InlineData("CeilingRoam")]
    public void A_monster_with_nothing_to_do_is_called(string state)
    {
        Assert.Equal(LureAction.Call, LurePolicy.Decide(BrainKind.Own, state, 10f, LongAgo));
    }

    [Theory]
    [InlineData(BrainKind.Own, "GoToPlayer")]
    [InlineData(BrainKind.Own, "SeekPlayer")]
    [InlineData(BrainKind.Own, "Notice")]
    [InlineData(BrainKind.Pack, "AttackPlayer")]
    [InlineData(BrainKind.Shared, "Chase")]
    public void A_monster_that_runs_after_a_player_is_pulled_off(BrainKind kind, string state)
    {
        Assert.Equal(LureAction.BreakOffAndCall, LurePolicy.Decide(kind, state, 10f, 0f));
        Assert.Equal(LureAction.BreakOffAndCall, LurePolicy.Decide(kind, state, 0.5f, 0f));
    }

    [Theory]
    [InlineData("Attack")]
    [InlineData("AttackPlayer")] // the Reaper's own attack, not the hunt of a pack
    [InlineData("Stun")]
    [InlineData("Spawn")]
    [InlineData("Despawn")]
    [InlineData("Leave")]
    [InlineData("PlayerPickup")]
    [InlineData("GoToPlayerOver")] // off the walkable floor: it has to find back by itself
    [InlineData("SomethingANewUpdateAdded")]
    public void Nothing_else_is_ever_cut_short(string state)
    {
        Assert.Equal(LureAction.None, LurePolicy.Decide(BrainKind.Own, state, 10f, LongAgo));
    }

    [Fact]
    public void A_monster_that_has_arrived_is_left_alone_until_it_wanders_off()
    {
        Assert.Equal(LureAction.None, LurePolicy.Decide(BrainKind.Own, "Idle", 1.5f, LongAgo));
        Assert.Equal(LureAction.Call, LurePolicy.Decide(BrainKind.Own, "Roam", 4f, LongAgo));
    }

    [Fact]
    public void A_monster_is_not_called_every_moment()
    {
        Assert.Equal(LureAction.None, LurePolicy.Decide(BrainKind.Own, "Idle", 10f, 0.2f));
        Assert.Equal(LureAction.None, LurePolicy.Decide(BrainKind.Own, "Investigate", 10f, 2f));
        Assert.Equal(LureAction.Call, LurePolicy.Decide(BrainKind.Own, "Investigate", 10f, 5f));
    }

    [Fact]
    public void A_decoy_wakes_up_shortly_after_it_landed()
    {
        var life = new DecoyLife(12f, 3f);

        Assert.False(life.Tick(1f, 0));
        life.Land();
        Assert.False(life.Tick(0.2f, 0));
        life.Land(); // it bounces: the clock must not start over
        Assert.True(life.Tick(0.3f, 0));
        Assert.Equal(DecoyPhase.Luring, life.Phase);
    }

    [Fact]
    public void A_decoy_nobody_reaches_winds_down()
    {
        DecoyLife life = Awake(12f, 3f);

        Assert.False(life.Tick(11.9f, 0));
        Assert.True(life.Tick(0.2f, 0));
        Assert.Equal(DecoyEnd.WoundDown, life.End);
    }

    [Fact]
    public void Monsters_smash_it_and_their_time_adds_up()
    {
        DecoyLife life = Awake(12f, 3f);

        life.Tick(2f, 1);
        life.Tick(1f, 0);
        Assert.Equal(DecoyPhase.Luring, life.Phase);
        Assert.True(life.Tick(1f, 2));
        Assert.Equal(DecoyEnd.Smashed, life.End);
    }

    [Fact]
    public void Smashing_can_be_switched_off()
    {
        DecoyLife life = Awake(12f, 0f);

        life.Tick(10f, 3);

        Assert.Equal(DecoyPhase.Luring, life.Phase);
    }

    [Fact]
    public void A_decoy_that_never_lands_is_lost()
    {
        var life = new DecoyLife(12f, 3f);

        Assert.True(life.Tick(DecoyLife.LongestFlight + 0.1f, 0));
        Assert.Equal(DecoyEnd.Lost, life.End);
    }

    [Fact]
    public void The_first_end_stays_the_end()
    {
        DecoyLife life = Awake(1f, 3f);
        life.Tick(2f, 0);

        life.Lose();

        Assert.False(life.Tick(5f, 5));
        Assert.Equal(DecoyEnd.WoundDown, life.End);
    }

    private static DecoyLife Awake(float lure, float smash)
    {
        var life = new DecoyLife(lure, smash);
        life.Land();
        life.Tick(1f, 0);
        return life;
    }
}
