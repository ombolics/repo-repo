using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class MonsterSoundDirectorTests
{
    // Defaults: idle growl every 6..14 s (ScriptedRandom(0) = 6 s), a step every 1.1 m.
    private static MonsterSoundDirector NewDirector(MonsterSoundSettings? settings = null)
    {
        return new MonsterSoundDirector(settings ?? new MonsterSoundSettings(), new ScriptedRandom(0f));
    }

    private static MonsterTick Tick(
        MonsterState state,
        bool changed = false,
        float speed = 0f,
        bool attackStarted = false,
        bool punchLanded = false,
        bool throwStarted = false,
        bool throwReleased = false)
    {
        return new MonsterTick(state, changed, speed, attackStarted, punchLanded, false, throwStarted, throwReleased);
    }

    [Fact]
    public void Noticing_a_target_from_idle_makes_the_alert_sound()
    {
        SoundCue cues = NewDirector().Update(Tick(MonsterState.Chase, changed: true, speed: 3.5f), 0.1f, moving: true);

        Assert.True(cues.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void Noticing_a_target_while_wandering_makes_the_alert_sound_too()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Wander, changed: true, speed: 1.5f), 0.1f, moving: true);

        SoundCue cues = director.Update(Tick(MonsterState.Chase, changed: true, speed: 3.5f), 0.1f, moving: true);

        Assert.True(cues.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void Spotting_the_target_again_during_a_search_makes_the_alert_sound_again()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Search, changed: true, speed: 2.5f), 0.1f, moving: true);

        SoundCue cues = director.Update(Tick(MonsterState.Chase, changed: true, speed: 3.5f), 0.1f, moving: true);

        Assert.True(cues.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void Going_back_to_the_chase_after_a_punch_is_not_a_new_alert()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Attack, changed: true, attackStarted: true), 0.1f, moving: false);

        SoundCue cues = director.Update(Tick(MonsterState.Chase, changed: true, speed: 3.5f), 0.1f, moving: true);

        Assert.False(cues.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void Going_back_to_the_chase_after_a_throw_is_not_a_new_alert()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Throw, changed: true, throwStarted: true), 0.1f, moving: false);

        SoundCue cues = director.Update(Tick(MonsterState.Chase, changed: true), 0.1f, moving: false);

        Assert.False(cues.HasFlag(SoundCue.Alert));
    }

    [Fact]
    public void A_punch_swings_and_then_hits()
    {
        MonsterSoundDirector director = NewDirector();

        Assert.True(director.Update(Tick(MonsterState.Attack, changed: true, attackStarted: true), 0.1f, false).HasFlag(SoundCue.AttackSwing));
        Assert.True(director.Update(Tick(MonsterState.Attack, punchLanded: true), 0.1f, false).HasFlag(SoundCue.PunchHit));
        Assert.Equal(SoundCue.None, director.Update(Tick(MonsterState.Attack), 0.1f, false));
    }

    [Fact]
    public void A_throw_makes_a_wind_up_sound_and_a_release_sound()
    {
        MonsterSoundDirector director = NewDirector();

        Assert.True(director.Update(Tick(MonsterState.Throw, changed: true, throwStarted: true), 0.1f, false).HasFlag(SoundCue.ThrowStart));
        Assert.True(director.Update(Tick(MonsterState.Throw, throwReleased: true), 0.1f, false).HasFlag(SoundCue.ThrowRelease));
    }

    [Fact]
    public void Dying_makes_the_death_sound_once_and_then_silence()
    {
        MonsterSoundDirector director = NewDirector();

        Assert.Equal(SoundCue.Death, director.Update(Tick(MonsterState.Dead, changed: true), 0.1f, false));
        Assert.Equal(SoundCue.None, director.Update(Tick(MonsterState.Dead), 30f, false));
    }

    [Fact]
    public void An_idle_monster_growls_now_and_then_at_the_random_interval()
    {
        MonsterSoundDirector director = NewDirector();

        SoundCue early = SoundCue.None;
        for (int i = 0; i < 55; i++)
        {
            early |= director.Update(Tick(MonsterState.Idle), 0.1f, false);
        }

        Assert.False(early.HasFlag(SoundCue.Idle)); // 5.5 s < 6 s

        SoundCue later = SoundCue.None;
        for (int i = 0; i < 10; i++)
        {
            later |= director.Update(Tick(MonsterState.Idle), 0.1f, false);
        }

        Assert.True(later.HasFlag(SoundCue.Idle));
    }

    [Fact]
    public void After_a_growl_the_next_one_waits_for_a_full_interval_again()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Idle), 6.1f, false);

        SoundCue cues = director.Update(Tick(MonsterState.Idle), 5f, false);

        Assert.False(cues.HasFlag(SoundCue.Idle));
    }

    [Fact]
    public void A_chasing_monster_does_not_growl_idly()
    {
        MonsterSoundDirector director = NewDirector();

        SoundCue cues = director.Update(Tick(MonsterState.Chase, speed: 0f), 60f, false);

        Assert.False(cues.HasFlag(SoundCue.Idle));
    }

    [Fact]
    public void Footsteps_follow_the_distance_walked()
    {
        MonsterSoundDirector director = NewDirector(); // 1.1 m per step, 2.2 m/s -> one step every 0.5 s

        int steps = 0;
        for (int i = 0; i < 20; i++) // 2 s
        {
            if (director.Update(Tick(MonsterState.Chase, speed: 2.2f), 0.1f, moving: true).HasFlag(SoundCue.Footstep))
            {
                steps++;
            }
        }

        Assert.InRange(steps, 3, 4);
    }

    [Fact]
    public void Running_makes_more_footsteps_than_strolling()
    {
        static int Steps(float speed)
        {
            MonsterSoundDirector director = NewDirector();
            int steps = 0;
            for (int i = 0; i < 100; i++)
            {
                if (director.Update(Tick(MonsterState.Chase, speed: speed), 0.1f, moving: true).HasFlag(SoundCue.Footstep))
                {
                    steps++;
                }
            }

            return steps;
        }

        Assert.True(Steps(3.5f) > Steps(1.5f));
    }

    [Fact]
    public void Standing_still_makes_no_footsteps_and_forgets_the_partial_step()
    {
        MonsterSoundDirector director = NewDirector();
        director.Update(Tick(MonsterState.Chase, speed: 3.5f), 0.25f, moving: true); // 0.875 m: almost a step

        SoundCue standing = director.Update(Tick(MonsterState.Chase, speed: 0f), 5f, moving: false);
        SoundCue again = director.Update(Tick(MonsterState.Chase, speed: 3.5f), 0.1f, moving: true); // 0.35 m only

        Assert.False(standing.HasFlag(SoundCue.Footstep));
        Assert.False(again.HasFlag(SoundCue.Footstep));
    }

    [Fact]
    public void A_very_long_frame_still_gives_only_one_footstep()
    {
        MonsterSoundDirector director = NewDirector();

        SoundCue cues = director.Update(Tick(MonsterState.Chase, speed: 3.5f), 10f, moving: true);

        Assert.True(cues.HasFlag(SoundCue.Footstep));
    }

    [Fact]
    public void A_state_where_the_body_does_not_move_makes_no_footsteps_even_with_a_speed_set()
    {
        MonsterSoundDirector director = NewDirector();

        SoundCue cues = director.Update(Tick(MonsterState.Wander, speed: 1.5f), 2f, moving: false);

        Assert.False(cues.HasFlag(SoundCue.Footstep));
    }
}
