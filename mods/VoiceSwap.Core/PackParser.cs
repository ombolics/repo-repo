using System;
using System.Collections.Generic;

namespace VoiceSwap.Core;

/// <summary>
/// Parses <c>pack.txt</c>. One rule per line: <c>ComponentType.soundField = clipA, clipB</c>. Blank lines and lines
/// starting with <c>#</c> are ignored; a <c>#</c> after the rule starts a comment. Clip names are file names without
/// extension (letters, digits, <c>_</c>, <c>-</c>). A plain text format on purpose: the game's Mono has no JSON library
/// we could rely on, and a rule list does not need one.
/// </summary>
public static class PackParser
{
    public static PackParseResult Parse(string text)
    {
        var rules = new List<PackRule>();
        var errors = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        var lines = (text ?? string.Empty).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var lineNumber = i + 1;
            var line = StripComment(lines[i]).Trim();
            if (line.Length == 0)
            {
                continue;
            }

            var equals = line.IndexOf('=');
            if (equals < 0)
            {
                errors.Add($"line {lineNumber}: expected 'Type.field = clip, clip'");
                continue;
            }

            var left = line.Substring(0, equals).Trim();
            var dot = left.IndexOf('.');
            if (dot <= 0 || dot == left.Length - 1 || left.IndexOf('.', dot + 1) >= 0)
            {
                errors.Add($"line {lineNumber}: '{left}' must look like Type.field");
                continue;
            }

            var type = left.Substring(0, dot).Trim();
            var field = left.Substring(dot + 1).Trim();
            if (!IsIdentifier(type) || !IsIdentifier(field))
            {
                errors.Add($"line {lineNumber}: '{left}' contains characters that are not letters, digits or '_'");
                continue;
            }

            var clips = ParseClips(line.Substring(equals + 1), lineNumber, errors);
            if (clips.Count == 0)
            {
                errors.Add($"line {lineNumber}: no valid clip names for {left}");
                continue;
            }

            var rule = new PackRule(type, field, clips, lineNumber);
            if (!seen.Add(rule.SlotKey))
            {
                errors.Add($"line {lineNumber}: {rule.SlotKey} is already set earlier in this pack (this line ignored)");
                continue;
            }

            rules.Add(rule);
        }

        return new PackParseResult(rules, errors);
    }

    private static List<string> ParseClips(string right, int lineNumber, List<string> errors)
    {
        var clips = new List<string>();
        foreach (var raw in right.Split(','))
        {
            var name = raw.Trim();
            if (name.Length == 0)
            {
                continue;
            }

            if (!IsClipName(name))
            {
                errors.Add($"line {lineNumber}: clip name '{name}' may only use letters, digits, '_' and '-' (no extension)");
                continue;
            }

            if (!clips.Contains(name))
            {
                clips.Add(name);
            }
        }

        return clips;
    }

    private static string StripComment(string line)
    {
        var hash = line.IndexOf('#');
        return hash < 0 ? line : line.Substring(0, hash);
    }

    private static bool IsIdentifier(string value)
    {
        if (value.Length == 0 || char.IsDigit(value[0]))
        {
            return false;
        }

        foreach (var c in value)
        {
            if (!IsAsciiLetterOrDigit(c) && c != '_')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsClipName(string value)
    {
        foreach (var c in value)
        {
            if (!IsAsciiLetterOrDigit(c) && c != '_' && c != '-')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiLetterOrDigit(char c) =>
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
}
