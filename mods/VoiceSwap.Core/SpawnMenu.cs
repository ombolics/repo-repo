using System;
using System.Collections.Generic;
using System.Linq;

namespace VoiceSwap.Core;

/// <summary>The numbered list of monsters that can be called up to hear their replaced voices.</summary>
public sealed class SpawnMenu
{
    /// <summary>One digit key per monster.</summary>
    public const int MaxEntries = 9;

    private IReadOnlyList<string> _names = Array.Empty<string>();

    public bool IsOpen { get; private set; }

    /// <summary>Opens the menu with the given monsters, sorted by name and without repeats.</summary>
    public void Open(IEnumerable<string> names)
    {
        _names = names.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).Take(MaxEntries).ToList();
        IsOpen = true;
    }

    public void Close() => IsOpen = false;

    /// <summary>The monster behind a digit key (1 to 9), or null if the menu is closed or has no such line.</summary>
    public string? Pick(int digit) => IsOpen && digit >= 1 && digit <= _names.Count ? _names[digit - 1] : null;

    /// <summary>What the menu shows.</summary>
    public string Text(string closeKey)
    {
        string list = _names.Count == 0
            ? "No monster with a replaced voice in this level's pools."
            : string.Join("\n", _names.Select((name, i) => $"{i + 1}  {name}"));
        return $"VOICESWAP: SPAWN\n{list}\n{closeKey}  close";
    }
}
