using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VoiceSwap.Core;

/// <summary>Decides which pack folders are loaded, and in which order.</summary>
public static class PackCatalog
{
    /// <summary>A mod package ships its packs as <c>voicepacks/&lt;name&gt;/pack.txt</c>, anywhere under the plugins folder.</summary>
    public const string InstalledParentFolder = "voicepacks";

    public static bool IsInstalledPack(string packFolder) =>
        string.Equals(
            Path.GetFileName(Path.GetDirectoryName(packFolder)),
            InstalledParentFolder,
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The player's own packs come first, so they claim their sound slots before installed ones; an installed pack with
    /// the same folder name as an earlier one is dropped. Each group is in alphabetical order of the folder name.
    /// </summary>
    public static IReadOnlyList<string> Order(IEnumerable<string> ownFolders, IEnumerable<string> installedFolders)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return ByName(ownFolders)
            .Concat(ByName(installedFolders))
            .Where(folder => seen.Add(Path.GetFileName(folder)))
            .ToList();
    }

    private static IEnumerable<string> ByName(IEnumerable<string> folders) =>
        folders
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(folder => folder, StringComparer.Ordinal);
}
