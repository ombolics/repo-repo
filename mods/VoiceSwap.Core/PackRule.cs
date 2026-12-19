using System.Collections.Generic;

namespace VoiceSwap.Core;

/// <summary>
/// One line of a voice pack: replace the clips of the sound slot <see cref="Field"/> on every game component whose
/// type is named <see cref="ComponentType"/> with the pack's clips named in <see cref="Clips"/> (no extension).
/// </summary>
public sealed class PackRule
{
    public PackRule(string componentType, string field, IReadOnlyList<string> clips, int line)
    {
        ComponentType = componentType;
        Field = field;
        Clips = clips;
        Line = line;
    }

    public string ComponentType { get; }

    public string Field { get; }

    public IReadOnlyList<string> Clips { get; }

    /// <summary>1-based line in pack.txt, for log messages.</summary>
    public int Line { get; }

    /// <summary>Stable identity of the slot, used to detect two rules (or two packs) claiming the same slot.</summary>
    public string SlotKey => ComponentType + "." + Field;
}

/// <summary>What a pack file contained: the usable rules and a human-readable message per rejected line.</summary>
public sealed class PackParseResult
{
    public PackParseResult(IReadOnlyList<PackRule> rules, IReadOnlyList<string> errors)
    {
        Rules = rules;
        Errors = errors;
    }

    public IReadOnlyList<PackRule> Rules { get; }

    public IReadOnlyList<string> Errors { get; }
}
