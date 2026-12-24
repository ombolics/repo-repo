using System;
using System.Collections.Generic;
using System.Linq;
using ExoticEnemies.Core.Singing;

namespace ExoticEnemies.Core.Tests.Singing;

public class SongLibraryTests
{
    public static IEnumerable<object[]> Ids => SongLibrary.All.Select(song => new object[] { song.Id });

    [Fact]
    public void The_library_holds_the_six_songs()
    {
        Assert.Equal(
            new[] { "boci_boci_tarka", "happy_birthday", "jingle_bells", "kis_karacsony", "mennybol_az_angyal", "we_wish_you" },
            SongLibrary.All.Select(song => song.Id));
    }

    [Theory]
    [InlineData("boci_boci_tarka", 16)]
    [InlineData("happy_birthday", 25)]
    [InlineData("jingle_bells", 32)]
    [InlineData("kis_karacsony", 24)]
    [InlineData("mennybol_az_angyal", 16)]
    [InlineData("we_wish_you", 24)]
    public void Every_song_has_its_length_and_a_syllable_on_every_note(string id, double beats)
    {
        Melody song = SongLibrary.Get(id);

        Assert.NotEqual("", song.Title);
        Assert.Equal(beats, song.TotalBeats, 6);
        Assert.All(song.Notes, note => Assert.NotEqual("", note.Syllable));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void No_song_asks_for_more_than_one_short_verse_or_chorus(string id)
    {
        Melody song = SongLibrary.Get(id);

        Assert.InRange(song.TotalBeats * 60 / song.BeatsPerMinute, 6, 15);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Sloppy_singing_of_the_right_song_is_spared(string id)
    {
        Assert.Equal(Verdict.Spared, Perform(id, (n, _) => n.Midi - 15 + (1.3 * Math.Sin(n.StartBeat * 7.3))).Verdict);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void A_monotone_voice_is_attacked_whatever_the_song(string id)
    {
        Assert.Equal(Verdict.Attack, Perform(id, (_, _) => 50).Verdict);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Silence_is_attacked_whatever_the_song(string id)
    {
        Assert.Equal(Verdict.Attack, VoiceSynth.Perform(SongLibrary.Get(id), new float[1]).Verdict);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Singing_only_one_half_is_attacked_whatever_the_song(string id)
    {
        Melody song = SongLibrary.Get(id);
        int middle = (int)(song.TotalBeats * 60 / song.BeatsPerMinute / 2 * VoiceSynth.Rate);
        float[] first = VoiceSynth.Sing(song, (n, _) => n.Midi - 12);
        float[] second = (float[])first.Clone();
        Array.Clear(first, middle, first.Length - middle);
        Array.Clear(second, 0, middle);

        Assert.Equal(Verdict.Attack, VoiceSynth.Perform(song, first).Verdict);
        Assert.Equal(Verdict.Attack, VoiceSynth.Perform(song, second).Verdict);
    }

    [Fact]
    public void Another_song_is_attacked_whatever_was_asked_for()
    {
        foreach (Melody asked in SongLibrary.All)
        {
            foreach (Melody sung in SongLibrary.All.Where(s => s.Id != asked.Id))
            {
                SingingJudge judge = VoiceSynth.Perform(asked, VoiceSynth.Sing(sung, (n, _) => n.Midi - 12));
                Assert.True(judge.Verdict == Verdict.Attack, $"{sung.Id} instead of {asked.Id}: {judge.Final}");
            }
        }
    }

    private static SingingJudge Perform(string id, Func<MelodyNote, double, double> pitch)
    {
        Melody song = SongLibrary.Get(id);
        return VoiceSynth.Perform(song, VoiceSynth.Sing(song, pitch, delay: 0.1));
    }
}
