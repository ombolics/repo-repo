using System.Collections.Generic;

namespace ExoticEnemies.Core.Singing;

/// <summary>One sung note. Times are in beats; rests are simply gaps between notes.</summary>
public sealed record MelodyNote(int Midi, double StartBeat, double Beats, string Syllable, int Line)
{
    public double EndBeat => StartBeat + Beats;
}

/// <summary>A single-voice tune with lyrics.</summary>
public sealed class Melody
{
    public Melody(string id, string title, double beatsPerMinute, IReadOnlyList<MelodyNote> notes, double totalBeats)
    {
        Id = id;
        Title = title;
        BeatsPerMinute = beatsPerMinute;
        Notes = notes;
        TotalBeats = totalBeats;
    }

    /// <summary>Stable name, used in the config.</summary>
    public string Id { get; }

    public string Title { get; }

    public double BeatsPerMinute { get; }

    public IReadOnlyList<MelodyNote> Notes { get; }

    public double TotalBeats { get; }

    /// <summary>Shorthand for the song the prototype started with.</summary>
    public static Melody JingleBells() => SongLibrary.Get("jingle_bells");
}
