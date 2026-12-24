using System.Linq;
using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class TargetSelectorTests
{
    private static TargetCandidate Player(int id, float distance, bool canSee = true) => new TargetCandidate(id, distance, canSee);

    [Fact]
    public void Nobody_around_means_no_target() => Assert.Null(TargetSelector.Select(1, System.Array.Empty<TargetCandidate>()));

    [Fact]
    public void A_visible_player_is_preferred_to_a_closer_hidden_one()
    {
        Assert.Equal(2, TargetSelector.Select(null, new[] { Player(1, 3f, canSee: false), Player(2, 9f) }));
    }

    [Fact]
    public void It_sticks_to_its_target_when_another_player_is_only_a_little_closer()
    {
        Assert.Equal(1, TargetSelector.Select(1, new[] { Player(1, 8f), Player(2, 6f) }));
    }

    [Fact]
    public void A_much_closer_visible_player_takes_over()
    {
        Assert.Equal(2, TargetSelector.Select(1, new[] { Player(1, 8f), Player(2, 3f) }));
    }

    [Fact]
    public void It_switches_to_a_visible_player_when_its_target_hides()
    {
        Assert.Equal(2, TargetSelector.Select(1, new[] { Player(1, 4f, canSee: false), Player(2, 9f) }));
    }

    [Fact]
    public void It_keeps_a_hidden_target_when_nobody_else_is_visible()
    {
        Assert.Equal(1, TargetSelector.Select(1, new[] { Player(1, 9f, canSee: false), Player(2, 2f, canSee: false) }));
    }

    [Fact]
    public void A_target_that_is_gone_is_replaced()
    {
        Assert.Equal(2, TargetSelector.Select(1, new[] { Player(2, 9f, canSee: false) }));
    }
}

public class MonsterHealthTests
{
    [Fact]
    public void Damage_adds_up_until_it_dies()
    {
        var health = new MonsterHealth(100);

        Assert.True(health.TryHit(1, 60, 0f));
        Assert.False(health.IsDead);
        Assert.True(health.TryHit(1, 60, 0f));

        Assert.True(health.IsDead);
        Assert.Equal(0, health.Current);
    }

    [Fact]
    public void The_same_swing_counts_only_once_until_the_immunity_runs_out()
    {
        var health = new MonsterHealth(100);
        health.TryHit(1, 10, 0.5f);

        Assert.False(health.TryHit(1, 10, 0.5f));
        Assert.Equal(90, health.Current);

        health.Tick(0.6f);
        Assert.True(health.TryHit(1, 10, 0.5f));
        Assert.Equal(80, health.Current);
    }

    [Fact]
    public void Another_source_hits_during_the_immunity_to_the_first()
    {
        var health = new MonsterHealth(100);
        health.TryHit(1, 10, 5f);

        Assert.True(health.TryHit(2, 10, 5f));
        Assert.Equal(80, health.Current);
    }

    [Fact]
    public void Negative_damage_does_not_heal()
    {
        var health = new MonsterHealth(100);
        health.TryHit(1, 50, 0f);
        health.TryHit(2, -30, 0f);

        Assert.Equal(50, health.Current);
    }

    [Fact]
    public void Zero_maximum_makes_it_invulnerable_but_hits_still_register()
    {
        var health = new MonsterHealth(0);

        Assert.True(health.TryHit(1, 1000, 0f));
        Assert.False(health.IsDead);
    }

    [Theory]
    [InlineData(1f, 3f, 0)]
    [InlineData(3f, 2f, 10)]
    [InlineData(6f, 2f, 20)]
    [InlineData(9f, 2f, 30)]
    [InlineData(3f, 0.01f, 1)]
    [InlineData(float.NaN, 2f, 0)]
    public void Faster_and_heavier_objects_hurt_more(float speed, float mass, int expected)
    {
        Assert.Equal(expected, ObjectImpact.Damage(speed, mass));
    }

    [Theory]
    [InlineData(6f, 2f, true)]
    [InlineData(6f, 0.5f, false)]
    [InlineData(3f, 5f, false)]
    public void Only_a_heavy_and_fast_object_stuns(float speed, float mass, bool expected)
    {
        Assert.Equal(expected, ObjectImpact.Stuns(speed, mass, stunMass: 1f));
    }
}

public class StuckDetectorTests
{
    [Fact]
    public void Pushing_against_something_is_reported_once_per_window()
    {
        var detector = new StuckDetector(patience: 1f);

        Assert.Equal(2, Enumerable.Range(0, 85).Count(_ => detector.Tick(0.025f, true, 0f)));
    }

    [Fact]
    public void Walking_is_not_being_stuck()
    {
        var detector = new StuckDetector(patience: 1f);

        Assert.DoesNotContain(true, Enumerable.Range(0, 100).Select(_ => detector.Tick(0.025f, true, 0.05f)));
    }

    [Fact]
    public void Standing_on_purpose_starts_the_window_again()
    {
        var detector = new StuckDetector(patience: 1f);
        detector.Tick(0.9f, true, 0f);
        detector.Tick(0.1f, false, 0f);

        Assert.False(detector.Tick(0.9f, true, 0f));
    }
}

public class SpawnScheduleTests
{
    private static SpawnSchedule NewSchedule() => new SpawnSchedule(
        new SpawnScheduleSettings
        {
            FirstSpawnMin = 10f,
            FirstSpawnMax = 10f,
            StayMin = 20f,
            StayMax = 20f,
            RespawnMin = 30f,
            RespawnMax = 30f,
        },
        new ScriptedRandom(0f));

    private static SpawnAction After(SpawnSchedule schedule, float seconds, bool present, bool dead = false, bool levelDone = false)
    {
        SpawnAction last = SpawnAction.None;
        for (int i = 0; i < (int)seconds; i++)
        {
            last = schedule.Tick(1f, present, dead, levelDone);
        }

        return last;
    }

    [Fact]
    public void The_first_visit_comes_after_the_first_wait()
    {
        SpawnSchedule schedule = NewSchedule();

        Assert.Equal(SpawnAction.None, After(schedule, 9f, present: false));
        Assert.Equal(SpawnAction.Spawn, After(schedule, 1f, present: false));
    }

    [Fact]
    public void A_failed_spawn_is_asked_for_again()
    {
        SpawnSchedule schedule = NewSchedule();
        After(schedule, 10f, present: false);

        Assert.Equal(SpawnAction.Spawn, After(schedule, 1f, present: false));
    }

    [Fact]
    public void It_is_told_to_leave_when_its_stay_is_over_and_comes_back_after_the_break()
    {
        SpawnSchedule schedule = NewSchedule();
        After(schedule, 10f, present: false);

        Assert.Equal(SpawnAction.None, After(schedule, 19f, present: true));
        Assert.Equal(SpawnAction.Leave, After(schedule, 1f, present: true));
        Assert.Equal(SpawnAction.None, After(schedule, 29f, present: false));
        Assert.Equal(SpawnAction.Spawn, After(schedule, 1f, present: false));
    }

    [Fact]
    public void A_killed_monster_stays_away_three_times_as_long()
    {
        SpawnSchedule schedule = NewSchedule();
        After(schedule, 5f, present: true);
        Assert.Equal(SpawnAction.None, After(schedule, 60f, present: true, dead: true));

        Assert.Equal(SpawnAction.None, After(schedule, 89f, present: false));
        Assert.Equal(SpawnAction.Spawn, After(schedule, 1f, present: false));
    }

    [Fact]
    public void Once_the_level_is_done_it_leaves_and_never_returns()
    {
        SpawnSchedule schedule = NewSchedule();

        Assert.Equal(SpawnAction.Leave, After(schedule, 1f, present: true, levelDone: true));
        Assert.Equal(SpawnAction.None, After(schedule, 500f, present: false, levelDone: true));
    }
}

public class MonsterMessageTests
{
    private static readonly int _channel = MonsterMessage.ChannelOf("SomeMod/SomeMonster");

    private static MonsterMessage Sample() => new MonsterMessage
    {
        Kind = MessageKind.Explosion,
        MonsterId = 42,
        Position = new Point3(1f, -2f, 3.5f),
        Target = new Point3(4f, 5f, 6f),
        Yaw = 90f,
        State = MonsterState.Throw,
        Moving = true,
        Amount = 1.2f,
        Damage = 30,
        Force = 4f,
    };

    [Fact]
    public void A_message_survives_the_trip()
    {
        Assert.True(MonsterMessage.TryDecode(Sample().Encode(_channel), _channel, out MonsterMessage back));
        Assert.Equal(Sample(), back);
    }

    [Fact]
    public void Foreign_or_cut_off_data_is_refused()
    {
        byte[] data = Sample().Encode(_channel);

        Assert.False(MonsterMessage.TryDecode(null, _channel, out _));
        Assert.False(MonsterMessage.TryDecode(new byte[data.Length], _channel, out _));
        Assert.False(MonsterMessage.TryDecode(data.Take(data.Length - 1).ToArray(), _channel, out _));
    }

    [Fact]
    public void Messages_about_another_monster_are_ignored()
    {
        int other = MonsterMessage.ChannelOf("SomeMod/AnotherMonster");

        Assert.False(MonsterMessage.TryDecode(Sample().Encode(other), _channel, out _));
    }

    [Fact]
    public void The_channel_is_the_same_on_every_machine()
    {
        Assert.Equal(1833254434, MonsterMessage.ChannelOf("SomeMod/SomeMonster"));
    }

    [Fact]
    public void Nonsense_values_are_refused()
    {
        MonsterMessage broken = Sample();
        broken.Position = new Point3(float.NaN, 0f, 0f);
        Assert.False(MonsterMessage.TryDecode(broken.Encode(_channel), _channel, out _));

        broken = Sample();
        broken.Damage = 1_000_000;
        Assert.False(MonsterMessage.TryDecode(broken.Encode(_channel), _channel, out _));

        broken = Sample();
        broken.Kind = (MessageKind)99;
        Assert.False(MonsterMessage.TryDecode(broken.Encode(_channel), _channel, out _));

        broken = Sample();
        broken.State = (MonsterState)99;
        Assert.False(MonsterMessage.TryDecode(broken.Encode(_channel), _channel, out _));
    }
}

public class DetectionTimeTests
{
    [Theory]
    [InlineData(2f, false, true, 0f)]
    [InlineData(8f, false, false, 1f)]
    [InlineData(8f, true, false, 2.5f)]
    [InlineData(8f, true, true, 5f)]
    public void Sneaking_takes_longer_to_notice_unless_right_next_to_it(float distance, bool crouching, bool crawling, float expected)
    {
        Assert.Equal(expected, MonsterVision.DetectionTime(distance, 3f, crouching, crawling, 1f, 2.5f, 5f));
    }
}

public class NewStateClipAndSoundTests
{
    [Fact]
    public void States_without_their_own_clip_borrow_a_fitting_one()
    {
        var matcher = new ClipMatcher(new[] { new ClipInfo("Run", 1f), new ClipInfo("Idle1", 1f) });

        Assert.Equal("Run", matcher.Pick(MonsterState.Investigate)!.Name);
        Assert.Equal("Run", matcher.Pick(MonsterState.Leave)!.Name);
        Assert.Equal("Run", matcher.Pick(MonsterState.BackAway)!.Name);
        Assert.Equal("Idle1", matcher.Pick(MonsterState.Stunned)!.Name);
        Assert.Equal("Idle1", matcher.Pick(MonsterState.Notice)!.Name);
    }

    [Fact]
    public void The_roar_comes_with_the_threat_pose_and_not_again_with_the_chase_after_it()
    {
        var director = new MonsterSoundDirector(new MonsterSoundSettings(), new ScriptedRandom(0f));

        SoundCue notice = director.Update(new MonsterTick(MonsterState.Notice, true, 0f, false, false, false), 0.1f, false);
        SoundCue chase = director.Update(new MonsterTick(MonsterState.Chase, true, 3f, false, false, false), 0.1f, true);

        Assert.True(notice.HasFlag(SoundCue.Alert));
        Assert.False(chase.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void Being_knocked_out_makes_a_noise_once()
    {
        var director = new MonsterSoundDirector(new MonsterSoundSettings(), new ScriptedRandom(0f));

        Assert.True(director.Update(new MonsterTick(MonsterState.Stunned, true, 0f, false, false, false), 0.1f, false).HasFlag(SoundCue.Hurt));
        Assert.False(director.Update(new MonsterTick(MonsterState.Stunned, false, 0f, false, false, false), 0.1f, false).HasFlag(SoundCue.Hurt));
    }
}
