using System;
using System.Collections.Generic;
using System.Linq;
using ExoticEnemies.Core.Singing;

namespace ExoticEnemies.Core.Tests.Singing;

public class SongPickerTests
{
    [Fact]
    public void Songs_vary_and_never_repeat_back_to_back()
    {
        var picker = new SongPicker(new Random(4).Next);
        List<string> picks = Enumerable.Range(0, 200).Select(_ => picker.Next(SongLibrary.All, _ => true)!.Id).ToList();

        Assert.Equal(SongLibrary.All.Count, picks.Distinct().Count());
        Assert.All(picks.Zip(picks.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
    }

    [Fact]
    public void Only_allowed_songs_are_picked()
    {
        var picker = new SongPicker(new Random(4).Next);

        Assert.Equal("jingle_bells", picker.Next(SongLibrary.All, id => id == "jingle_bells")!.Id);
        Assert.Equal("jingle_bells", picker.Next(SongLibrary.All, id => id == "jingle_bells")!.Id);
        Assert.Null(picker.Next(SongLibrary.All, _ => false));
    }
}
