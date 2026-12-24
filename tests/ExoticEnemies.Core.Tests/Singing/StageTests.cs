using System;
using System.Collections.Generic;
using System.Linq;
using ExoticEnemies.Core.Singing;

namespace ExoticEnemies.Core.Tests.Singing;

public class StageTests
{
    private static readonly StageStart _start = new(7, 3, "kis_karacsony", 1f, 0.55f, 3f);

    [Fact]
    public void Messages_survive_the_network()
    {
        VoiceBatch batch = VoiceBatch.Of(7, 1.23, MicrophoneState.Muted, new[] { new PitchFrame(1.2, 60.5, 0.1), new PitchFrame(1.225, double.NaN, 0) });

        Assert.Equal(_start, StageMessage.Decode(_start.Encode()));
        Assert.Equal(new StageOver(7, StageEnd.Spared), StageMessage.Decode(new StageOver(7, StageEnd.Spared).Encode()));
        var read = Assert.IsType<VoiceBatch>(StageMessage.Decode(batch.Encode()));
        Assert.Equal(batch.Time, read.Time);
        Assert.Equal(MicrophoneState.Muted, read.Microphone);
        Assert.Equal(batch.Frames, read.Frames);
    }

    [Fact]
    public void Malformed_messages_are_ignored()
    {
        byte[] start = _start.Encode();
        byte[] batch = VoiceBatch.Of(7, 1, MicrophoneState.Working, new[] { new PitchFrame(1, 60, 0.1) }).Encode();

        Assert.Null(StageMessage.Decode(null));
        Assert.Null(StageMessage.Decode(new byte[20]));
        Assert.Null(StageMessage.Decode(start.Concat(new byte[] { 0 }).ToArray()));
        for (int length = 0; length < batch.Length; length++)
        {
            Assert.Null(StageMessage.Decode(batch.Take(length).ToArray()));
        }

        Assert.Null(StageMessage.Decode((_start with { Tempo = 0f }).Encode()));
        Assert.Null(StageMessage.Decode((_start with { Threshold = float.NaN }).Encode()));
        Assert.Null(StageMessage.Decode((new StageOver(7, (StageEnd)9)).Encode()));
        Assert.Null(StageMessage.Decode(VoiceBatch.Of(7, double.PositiveInfinity, MicrophoneState.Working, Array.Empty<PitchFrame>()).Encode()));
    }

    [Theory]
    [InlineData(-14, StageEnd.Spared)]
    [InlineData(double.NaN, StageEnd.Attack)]
    public void Every_machine_reaches_the_same_result(double key, StageEnd expected)
    {
        Performance singer = Performance.Begin(_start, 0)!;
        Performance other = Performance.Begin(_start, 0)!;
        float[] sound = VoiceSynth.Sing(singer.Song, (n, _) => double.IsNaN(key) ? 50 : n.Midi + key, delay: 0.2);
        var tracker = new PitchTracker(VoiceSynth.Rate);
        const int Chunk = VoiceSynth.Rate / 10;
        var buffer = new float[Chunk];
        for (int at = 0; !singer.Judge.IsFinished; at += Chunk)
        {
            Array.Clear(buffer);
            if (at < sound.Length)
            {
                Array.Copy(sound, at, buffer, 0, Math.Min(Chunk, sound.Length - at));
            }

            double time = (double)(at + Chunk) / VoiceSynth.Rate;
            var heard = new List<PitchFrame>();
            tracker.Push(buffer, Chunk, time, heard);
            VoiceBatch batch = VoiceBatch.Of(7, time, MicrophoneState.Working, heard);
            singer.Hear(batch, time);

            // The others get it later, but in the same order.
            other.Hear((VoiceBatch)StageMessage.Decode(batch.Encode())!, time + 0.3);
            Assert.Equal(singer.Judge.Live, other.Judge.Live);
        }

        Assert.Equal(singer.Judge.Final, other.Judge.Final);
        Assert.Equal(singer.Judge.AttackTime, other.Judge.AttackTime);
        Assert.Equal(expected, singer.Outcome(0));
        Assert.Equal(expected, other.Outcome(0));
    }

    [Fact]
    public void A_singer_who_cannot_be_heard_for_technical_reasons_is_let_go()
    {
        Performance silent = Performance.Begin(_start, 100)!;
        Assert.Null(silent.Outcome(105));
        Assert.Equal(StageEnd.Spared, silent.Outcome(107));

        Performance without = Performance.Begin(_start, 100)!;
        without.Hear(VoiceBatch.Of(7, -2, MicrophoneState.Missing, Array.Empty<PitchFrame>()), 101);
        Assert.Equal(StageEnd.Spared, without.Outcome(101));
    }

    [Fact]
    public void A_muted_singer_is_attacked()
    {
        Performance muted = Performance.Begin(_start, 0)!;
        for (float t = 0; t < 8; t += 0.1f)
        {
            muted.Hear(VoiceBatch.Of(7, t, MicrophoneState.Muted, Array.Empty<PitchFrame>()), t);
        }

        Assert.Equal(StageEnd.Attack, muted.Outcome(8));
    }

    [Fact]
    public void An_unknown_song_is_refused()
    {
        Assert.Null(Performance.Begin(_start with { SongId = "nope" }, 0));
    }
}
