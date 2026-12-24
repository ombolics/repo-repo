using System;
using System.Linq;
using CustomEnemies.Core.Singing;

namespace CustomEnemies.Core.Tests.Singing;

public class AbcParserTests
{
    [Fact]
    public void Jingle_bells_has_sixteen_bars_and_a_syllable_on_every_note()
    {
        Melody song = Melody.JingleBells();

        Assert.Equal("Jingle Bells", song.Title);
        Assert.Equal(64, song.TotalBeats);
        Assert.All(song.Notes, n => Assert.NotEqual("", n.Syllable));
        Assert.Equal(new[] { 76, 76, 76, 76, 76, 76, 76, 79, 72, 74, 76 }, song.Notes.Take(11).Select(n => n.Midi));
        Assert.StartsWith("Jingle bells, Jingle bells, ", string.Concat(song.Notes.Select(n => n.Syllable)));
    }

    [Fact]
    public void Lengths_octaves_accidentals_and_rests_are_read()
    {
        Melody song = AbcParser.Parse("T:x\nK:C\nC, ^c'3/2 z2 _B/ |");

        Assert.Equal(new[] { 48, 85, 70 }, song.Notes.Select(n => n.Midi));
        Assert.Equal(new[] { 0, 1, 4.5 }, song.Notes.Select(n => n.StartBeat));
        Assert.Equal(5, song.TotalBeats);
    }

    [Fact]
    public void Unsupported_notation_is_refused()
    {
        Assert.Throws<FormatException>(() => AbcParser.Parse("K:G\nc"));
        Assert.Throws<FormatException>(() => AbcParser.Parse("K:C\nc (3def"));
        Assert.Throws<FormatException>(() => AbcParser.Parse("K:C\nc\nw: too ma-ny"));
    }
}
