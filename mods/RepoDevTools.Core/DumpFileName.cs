using System;
using System.Globalization;
using System.Text;

namespace RepoDevTools.Core;

/// <summary>File names for dumps: one per game version, level number and level, so later levels do not overwrite earlier ones.</summary>
public static class DumpFileName
{
    /// <summary>For example <c>balance_v0.5.4_L03_Level-Manor</c> (no extension).</summary>
    public static string Build(string? gameVersion, int levelsCompleted, string? levelName)
    {
        string level = Math.Max(0, levelsCompleted).ToString("00", CultureInfo.InvariantCulture);
        return $"balance_{Clean(gameVersion, "unknown-version")}_L{level}_{Clean(levelName, "no-level")}";
    }

    /// <summary>Keeps letters, digits, '.' and '-'; every other run of characters becomes one '-'.</summary>
    public static string Clean(string? text, string fallback)
    {
        var result = new StringBuilder();
        foreach (char c in text ?? string.Empty)
        {
            bool keep = c < 128 && (char.IsLetterOrDigit(c) || c == '.' || c == '-');
            if (keep && c != '-')
            {
                result.Append(c);
            }
            else if (result.Length > 0 && result[result.Length - 1] != '-')
            {
                result.Append('-');
            }
        }

        string cleaned = result.ToString().Trim('-', '.');
        return cleaned.Length == 0 ? fallback : cleaned;
    }
}
