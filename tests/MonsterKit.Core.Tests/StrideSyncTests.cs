using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class StrideSyncTests
{
    private const float Frame = 1f / 60f;

    private static float After(StrideSync sync, float seconds, float bodySpeed, float clipSpeed)
    {
        float playback = 0f;
        for (float t = 0f; t < seconds; t += Frame)
        {
            playback = sync.Update(bodySpeed * Frame, Frame, clipSpeed);
        }

        return playback;
    }

    [Theory]
    [InlineData(1.5f, 1.5f, 1f)]
    [InlineData(2.5f, 1.5f, 1.667f)]
    [InlineData(1.75f, 3.5f, 0.5f)]
    public void The_clip_follows_the_speed_of_the_body(float bodySpeed, float clipSpeed, float expected)
    {
        Assert.Equal(expected, After(new StrideSync(), 1f, bodySpeed, clipSpeed), 2);
    }

    [Fact]
    public void A_body_that_is_held_up_steps_slowly_but_never_freezes()
    {
        var sync = new StrideSync();
        sync.Restart(3.5f);

        Assert.Equal(0.2f, After(sync, 1f, 0f, 3.5f), 3);
    }

    [Fact]
    public void A_jump_in_position_does_not_make_the_legs_whirl()
    {
        var sync = new StrideSync();
        sync.Restart(1.5f);

        Assert.Equal(2f, sync.Update(5f, Frame, 1.5f), 3);
    }

    [Fact]
    public void A_clip_of_unknown_speed_plays_as_it_is()
    {
        Assert.Equal(1f, After(new StrideSync(), 1f, 3f, 0f));
    }
}
