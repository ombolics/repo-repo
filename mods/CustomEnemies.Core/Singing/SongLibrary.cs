using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CustomEnemies.Core.Singing;

/// <summary>The songs that ship with the mod, read from the <c>Songs</c> folder of this project.</summary>
public static class SongLibrary
{
    private const string Extension = ".abc";
    private static readonly Lazy<IReadOnlyList<Melody>> _loaded = new(Load);

    /// <summary>All songs, ordered by <see cref="Melody.Id"/>.</summary>
    public static IReadOnlyList<Melody> All => _loaded.Value;

    /// <summary>The song with the given id (its file name without extension).</summary>
    public static Melody Get(string id) => All.First(song => song.Id == id);

    private static IReadOnlyList<Melody> Load()
    {
        Assembly assembly = typeof(SongLibrary).Assembly;
        var songs = new List<Melody>();
        foreach (string name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(Extension, StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            songs.Add(AbcParser.Parse(reader.ReadToEnd(), name.Substring(0, name.Length - Extension.Length)));
        }

        return songs.OrderBy(song => song.Id, StringComparer.Ordinal).ToList();
    }
}
