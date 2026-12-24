using System.Linq;
using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class ClipMatcherTests
{
    private static ClipMatcher MatcherFor(params string[] names)
    {
        return new ClipMatcher(names.Select(n => new ClipInfo(n, n.Contains("Additive") ? 0f : 1f)));
    }

    // A clip list shaped like a typical character pack, with extras the monster must ignore.
    private static readonly string[] _fullSet =
    {
        "Attack1", "Attack2", "Attack_Passive", "Crit", "Dance", "Death", "Idle1", "Idle2", "Idle3", "Run", "Laugh", "Taunt",
        "Spell1", "Spell2", "Channel", "Pose_Additive",
    };

    [Fact]
    public void Idle_rotates_through_the_idle_clips_and_wraps_around()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);

        string?[] names = Enumerable.Range(0, 4).Select(_ => matcher.Pick(MonsterState.Idle)?.Name).ToArray();

        Assert.Equal(new[] { "Idle1", "Idle2", "Idle3", "Idle1" }, names);
    }

    [Fact]
    public void Attack_alternates_between_the_attack_clips()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);

        string?[] names = Enumerable.Range(0, 3).Select(_ => matcher.Pick(MonsterState.Attack)?.Name).ToArray();

        Assert.Equal(new[] { "Attack1", "Attack2", "Attack1" }, names);
    }

    [Fact]
    public void The_passive_attack_stance_is_not_used_as_a_punch()
    {
        ClipMatcher matcher = MatcherFor("Attack_Passive", "Attack1");

        Assert.All(Enumerable.Range(0, 4), _ => Assert.Equal("Attack1", matcher.Pick(MonsterState.Attack)?.Name));
    }

    [Fact]
    public void Wander_and_chase_both_use_the_run_clip_when_there_is_no_walk_clip()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);

        Assert.Equal("Run", matcher.Pick(MonsterState.Wander)?.Name);
        Assert.Equal("Run", matcher.Pick(MonsterState.Chase)?.Name);
    }

    [Fact]
    public void Wander_prefers_a_walk_clip_when_the_model_has_one()
    {
        ClipMatcher matcher = MatcherFor("Walk", "Run", "Idle");

        Assert.Equal("Walk", matcher.Pick(MonsterState.Wander)?.Name);
        Assert.Equal("Run", matcher.Pick(MonsterState.Chase)?.Name);
    }

    [Fact]
    public void Dead_uses_the_death_clip()
    {
        Assert.Equal("Death", MatcherFor(_fullSet).Pick(MonsterState.Dead)?.Name);
    }

    [Fact]
    public void Matching_ignores_letter_case()
    {
        ClipMatcher matcher = MatcherFor("idle_A", "RUN_fast", "ATTACK_one", "death_01");

        Assert.Equal("idle_A", matcher.Pick(MonsterState.Idle)?.Name);
        Assert.Equal("RUN_fast", matcher.Pick(MonsterState.Chase)?.Name);
        Assert.Equal("ATTACK_one", matcher.Pick(MonsterState.Attack)?.Name);
        Assert.Equal("death_01", matcher.Pick(MonsterState.Dead)?.Name);
    }

    [Fact]
    public void Similar_names_are_found_through_the_fallback_fragments()
    {
        ClipMatcher matcher = MatcherFor("Breathing", "Jog", "Punch_Right", "Die");

        Assert.Equal("Breathing", matcher.Pick(MonsterState.Idle)?.Name);
        Assert.Equal("Jog", matcher.Pick(MonsterState.Chase)?.Name);
        Assert.Equal("Punch_Right", matcher.Pick(MonsterState.Attack)?.Name);
        Assert.Equal("Die", matcher.Pick(MonsterState.Dead)?.Name);
    }

    [Fact]
    public void Additive_and_zero_length_clips_are_never_picked()
    {
        var matcher = new ClipMatcher(new[]
        {
            new ClipInfo("Idle_Additive", 1f),
            new ClipInfo("Idle_Empty", 0f),
            new ClipInfo("Idle_Real", 2f),
        });

        Assert.All(Enumerable.Range(0, 3), _ => Assert.Equal("Idle_Real", matcher.Pick(MonsterState.Idle)?.Name));
    }

    [Fact]
    public void A_state_without_a_matching_clip_gives_none_instead_of_throwing()
    {
        ClipMatcher matcher = MatcherFor("Dance", "Wave");

        foreach (MonsterState state in System.Enum.GetValues(typeof(MonsterState)))
        {
            Assert.Null(matcher.Pick(state));
        }
    }

    [Fact]
    public void No_clips_at_all_gives_none_for_every_state()
    {
        Assert.Null(new ClipMatcher(null).Pick(MonsterState.Idle));
        Assert.Null(new ClipMatcher(System.Array.Empty<ClipInfo>()).Pick(MonsterState.Dead));
    }

    [Fact]
    public void Clips_with_empty_names_are_skipped()
    {
        var matcher = new ClipMatcher(new[] { new ClipInfo(string.Empty, 1f), new ClipInfo("   ", 1f) });

        Assert.Null(matcher.Pick(MonsterState.Idle));
    }

    [Fact]
    public void Idle_and_movement_loop_while_attack_and_death_play_once()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);

        Assert.True(matcher.Pick(MonsterState.Idle)!.Loop);
        Assert.True(matcher.Pick(MonsterState.Chase)!.Loop);
        Assert.True(matcher.Pick(MonsterState.Wander)!.Loop);
        Assert.False(matcher.Pick(MonsterState.Attack)!.Loop);
        Assert.False(matcher.Pick(MonsterState.Dead)!.Loop);
    }

    [Fact]
    public void A_choice_carries_the_clip_length()
    {
        var matcher = new ClipMatcher(new[] { new ClipInfo("Attack1", 1.07f) });

        Assert.Equal(1.07f, matcher.Pick(MonsterState.Attack)!.Length);
    }

    [Fact]
    public void Peeking_does_not_advance_the_rotation()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);

        matcher.Peek(MonsterState.Idle);
        matcher.Peek(MonsterState.Idle);

        Assert.Equal("Idle1", matcher.Pick(MonsterState.Idle)?.Name);
    }

    [Fact]
    public void Wander_plays_the_shared_run_clip_slower_in_proportion_to_the_speeds()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);
        ClipChoice? run = matcher.Pick(MonsterState.Wander);

        Assert.Equal(0.5f, matcher.PlaybackSpeed(MonsterState.Wander, run, 1.75f, 3.5f), 3);
    }

    [Fact]
    public void Wander_speed_ratio_is_kept_within_sane_limits()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);
        ClipChoice? run = matcher.Pick(MonsterState.Wander);

        Assert.Equal(0.25f, matcher.PlaybackSpeed(MonsterState.Wander, run, 0.1f, 3.5f));
        Assert.Equal(1f, matcher.PlaybackSpeed(MonsterState.Wander, run, 9f, 3.5f));
    }

    [Fact]
    public void Search_moves_with_the_same_clip_as_wander_and_plays_it_in_proportion_to_its_own_speed()
    {
        ClipMatcher matcher = MatcherFor(_fullSet);
        ClipChoice? run = matcher.Pick(MonsterState.Search);

        Assert.Equal("Run", run?.Name);
        Assert.Equal(0.5f, matcher.PlaybackSpeed(MonsterState.Search, run, 1.75f, 3.5f), 3);
    }

    [Fact]
    public void Playback_speed_is_normal_for_everything_but_the_shared_wander_clip()
    {
        ClipMatcher matcher = MatcherFor("Walk", "Run", "Idle", "Attack1");

        Assert.Equal(1f, matcher.PlaybackSpeed(MonsterState.Wander, matcher.Pick(MonsterState.Wander), 1.5f, 3.5f));
        Assert.Equal(1f, matcher.PlaybackSpeed(MonsterState.Chase, matcher.Pick(MonsterState.Chase), 1.5f, 3.5f));
        Assert.Equal(1f, matcher.PlaybackSpeed(MonsterState.Idle, matcher.Pick(MonsterState.Idle), 1.5f, 3.5f));
        Assert.Equal(1f, matcher.PlaybackSpeed(MonsterState.Wander, null, 1.5f, 3.5f));
    }
}

public class ClipMatcherThrowTests
{
    private static ClipMatcher MatcherFor(params string[] names)
    {
        return new ClipMatcher(names.Select(n => new ClipInfo(n, 1f)));
    }

    [Fact]
    public void Throw_prefers_a_clip_named_after_throwing()
    {
        ClipMatcher matcher = MatcherFor("Spell1", "Throw_Barrel", "Idle");

        Assert.Equal("Throw_Barrel", matcher.Pick(MonsterState.Throw)?.Name);
    }

    [Fact]
    public void Throw_falls_back_to_the_first_spell_clip_and_ignores_the_wind_up_and_loop_parts_that_follow()
    {
        ClipMatcher matcher = MatcherFor("Spell1", "Spell2", "Spell2_Windup", "Spell2_Loop");

        Assert.Equal("Spell1", matcher.Pick(MonsterState.Throw)?.Name);
        Assert.Equal("Spell1", matcher.Pick(MonsterState.Throw)?.Name);
    }

    [Fact]
    public void A_throw_clip_plays_once_and_without_a_clip_there_is_none()
    {
        Assert.False(MatcherFor("Spell1").Pick(MonsterState.Throw)!.Loop);
        Assert.Null(MatcherFor("Idle", "Run").Pick(MonsterState.Throw));
    }

    [Fact]
    public void An_override_forces_the_named_clip_for_a_state_ignoring_letter_case()
    {
        ClipMatcher matcher = MatcherFor("Spell1", "Spell3", "Taunt");

        Assert.True(matcher.Override(MonsterState.Throw, " spell3 "));

        Assert.Equal("Spell3", matcher.Pick(MonsterState.Throw)?.Name);
    }

    [Fact]
    public void An_override_naming_a_missing_clip_or_nothing_changes_nothing()
    {
        ClipMatcher matcher = MatcherFor("Spell1", "Spell3");

        Assert.False(matcher.Override(MonsterState.Throw, "Nope"));
        Assert.False(matcher.Override(MonsterState.Throw, ""));
        Assert.False(matcher.Override(MonsterState.Throw, null));

        Assert.Equal("Spell1", matcher.Pick(MonsterState.Throw)?.Name);
    }

    [Fact]
    public void An_override_cannot_select_an_additive_clip()
    {
        var matcher = new ClipMatcher(new[] { new ClipInfo("Pose_Additive", 0f), new ClipInfo("Spell1", 1f) });

        Assert.False(matcher.Override(MonsterState.Throw, "Pose_Additive"));
    }
}
