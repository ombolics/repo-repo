using System;
using System.Collections;
using System.Globalization;

namespace RepoDevTools.Core;

/// <summary>Culture-independent text for dump values, shared by the JSON and Markdown writers.</summary>
internal static class DumpValueText
{
    /// <summary>Shortest round-trip text of a finite number (invariant culture: always a '.' decimal point).</summary>
    public static string Number(object number)
    {
        switch (number)
        {
            case float f:
                return f.ToString("R", CultureInfo.InvariantCulture);
            case double d:
                return d.ToString("R", CultureInfo.InvariantCulture);
            case IFormattable formattable:
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            default:
                throw new ArgumentException($"Not a number: {number.GetType()}", nameof(number));
        }
    }

    public static bool IsNumber(object value) =>
        value is float || value is double || value is decimal
        || value is sbyte || value is byte || value is short || value is ushort
        || value is int || value is uint || value is long || value is ulong;

    /// <summary>NaN / +Infinity / -Infinity have no JSON number form; returns their name, or null for finite values.</summary>
    public static string? NonFiniteName(object value)
    {
        double d;
        switch (value)
        {
            case float f:
                d = f;
                break;
            case double dd:
                d = dd;
                break;
            default:
                return null;
        }

        if (double.IsNaN(d))
        {
            return "NaN";
        }

        if (double.IsPositiveInfinity(d))
        {
            return "Infinity";
        }

        return double.IsNegativeInfinity(d) ? "-Infinity" : null;
    }

    /// <summary>A sequence value (string arrays/lists); strings themselves are not sequences here.</summary>
    public static bool IsSequence(object value) => value is IEnumerable && !(value is string);
}
