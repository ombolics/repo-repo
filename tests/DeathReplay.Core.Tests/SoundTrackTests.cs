using System;
using System.Linq;

namespace DeathReplay.Core.Tests;

public sealed class SoundTrackTests
{
    private static float[] Constant(int count, float value) => Enumerable.Repeat(value, count).ToArray();

    [Fact]
    public void Read_returns_what_was_written_at_that_time()
    {
        var track = new SoundTrack(100, 10);
        track.Write(Constant(100, 0.5f), 100, 100, endTime: 6);

        float[] sound = track.Read(4.5, 6.5);

        Assert.Equal(200, sound.Length);
        Assert.Equal(0f, sound[49]);
        Assert.All(sound[50..150], s => Assert.Equal(0.5f, s));
        Assert.Equal(0f, sound[150]);
    }

    [Fact]
    public void A_pause_of_the_source_becomes_silence_so_later_sound_stays_in_sync()
    {
        var track = new SoundTrack(100, 10);
        track.Write(Constant(100, 0.5f), 100, 100, endTime: 1);
        track.Write(Constant(100, 0.7f), 100, 100, endTime: 4);

        float[] sound = track.Read(0, 4);

        Assert.Equal(0.5f, sound[99]);
        Assert.All(sound[100..300], s => Assert.Equal(0f, s));
        Assert.Equal(0.7f, sound[300]);
    }

    [Fact]
    public void Small_timing_errors_do_not_tear_the_sound()
    {
        var track = new SoundTrack(1000, 10);
        double[] ends = { 1.0, 1.13, 1.18, 1.33 };
        foreach (double end in ends)
        {
            track.Write(Constant(100, 0.5f), 100, 1000, end);
        }

        Assert.All(track.Read(0.9, 1.3), s => Assert.Equal(0.5f, s));
    }

    [Fact]
    public void A_burst_after_a_hitch_keeps_the_sound_before_it()
    {
        var track = new SoundTrack(1000, 10);
        track.Write(Constant(1000, 0.5f), 1000, 1000, 1);
        track.Write(Constant(400, 0.6f), 400, 1000, 2);
        track.Write(Constant(400, 0.7f), 400, 1000, 2.01);

        float[] sound = track.Read(0, 2);

        Assert.All(sound[..1000], s => Assert.Equal(0.5f, s));
        Assert.Equal(0.7f, sound[1900]);
    }

    [Fact]
    public void Old_sound_is_forgotten()
    {
        var track = new SoundTrack(100, 2);
        for (int second = 1; second <= 5; second++)
        {
            track.Write(Constant(100, second), 100, 100, second);
        }

        float[] sound = track.Read(0, 5);

        Assert.All(sound[..300], s => Assert.Equal(0f, s));
        Assert.Equal(4f, sound[310]);
        Assert.Equal(5f, sound[499]);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(2000)]
    [InlineData(1470)]
    public void Another_sample_rate_keeps_length_and_pitch(int inputRate)
    {
        var track = new SoundTrack(1000, 5);
        int chunk = inputRate / 10;
        for (int c = 0; c < 20; c++)
        {
            float[] samples = Enumerable.Range(c * chunk, chunk)
                .Select(i => (float)Math.Sin(2 * Math.PI * 5 * i / inputRate)).ToArray();
            track.Write(samples, chunk, inputRate, (c + 1) * 0.1);
        }

        float[] sound = track.Read(0, 2);

        for (int i = 10; i < 1980; i++)
        {
            // The conversion may be late by one input sample.
            Assert.Equal(Math.Sin(2 * Math.PI * 5 * i / 1000.0), sound[i], 0.08);
        }
    }

    [Fact]
    public void Mix_adds_the_voice_and_stays_within_full_volume()
    {
        float[] mix = SoundMixer.Mix(new[] { 0.2f, 0.8f, -0.9f }, new[] { 0.1f, 0.5f }, 2f);

        Assert.Equal(0.4f, mix[0], 0.001f);
        Assert.Equal(1f, mix[1]);
        Assert.Equal(-0.9f, mix[2]);
    }
}
