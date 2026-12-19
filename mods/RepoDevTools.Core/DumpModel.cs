using System;
using System.Collections.Generic;

namespace RepoDevTools.Core;

// Plain data the plugin fills from the running game and the writers turn into JSON / Markdown.
// Allowed cell / field values: null, bool, string, any .NET number, or a sequence of strings (IEnumerable<string>).

/// <summary>Everything one dump contains, in output order: context, tables, then raw components.</summary>
public sealed class BalanceDump
{
    public BalanceDump(string title)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
    }

    public string Title { get; }

    /// <summary>Game version, level, run progress, multiplayer state: what the numbers below depend on.</summary>
    public List<DumpField> Context { get; } = new List<DumpField>();

    /// <summary>Derived and per-asset tables (per-level values, enemy setups, valuables, items).</summary>
    public List<DumpTable> Tables { get; } = new List<DumpTable>();

    /// <summary>Raw curves and field values of game objects (directors, the current level).</summary>
    public List<ComponentDump> Components { get; } = new List<ComponentDump>();
}

public sealed class DumpField
{
    public DumpField(string name, object? value)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Value = value;
    }

    public string Name { get; }

    public object? Value { get; }
}

/// <summary>One Unity keyframe. Tangents are +/-Infinity for stepped (constant) keys.</summary>
public readonly struct CurveKey
{
    public CurveKey(float time, float value, float inTangent, float outTangent)
    {
        Time = time;
        Value = value;
        InTangent = inTangent;
        OutTangent = outTangent;
    }

    public float Time { get; }

    public float Value { get; }

    public float InTangent { get; }

    public float OutTangent { get; }
}

public readonly struct CurveSample
{
    public CurveSample(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float X { get; }

    public float Y { get; }
}

public sealed class CurveDump
{
    public CurveDump(string name, IReadOnlyList<CurveKey> keys, IReadOnlyList<CurveSample> samples)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Keys = keys ?? throw new ArgumentNullException(nameof(keys));
        Samples = samples ?? throw new ArgumentNullException(nameof(samples));
    }

    public string Name { get; }

    public IReadOnlyList<CurveKey> Keys { get; }

    public IReadOnlyList<CurveSample> Samples { get; }
}

/// <summary>The curves and plain field values of one game object, as read at dump time.</summary>
public sealed class ComponentDump
{
    public ComponentDump(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }

    public string Name { get; }

    /// <summary>False when the object did not exist in the scene (the lists below are then empty).</summary>
    public bool Found { get; set; } = true;

    public string? Note { get; set; }

    public List<CurveDump> Curves { get; } = new List<CurveDump>();

    public List<DumpField> Fields { get; } = new List<DumpField>();
}

public sealed class DumpTable
{
    private readonly List<IReadOnlyList<object?>> _rows = new List<IReadOnlyList<object?>>();

    public DumpTable(string name, IEnumerable<string> columns, string? description = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Columns = new List<string>(columns ?? throw new ArgumentNullException(nameof(columns)));
        Description = description;
    }

    public string Name { get; }

    public string? Description { get; }

    public IReadOnlyList<string> Columns { get; }

    public IReadOnlyList<IReadOnlyList<object?>> Rows => _rows;

    public void AddRow(params object?[] cells)
    {
        if (cells is null)
        {
            throw new ArgumentNullException(nameof(cells));
        }

        if (cells.Length != Columns.Count)
        {
            throw new ArgumentException($"Table '{Name}' has {Columns.Count} columns, got {cells.Length} cells.", nameof(cells));
        }

        _rows.Add(cells);
    }

    /// <summary>
    /// Builds a table from records that may have different fields (e.g. assets of different game versions):
    /// columns are the union of field names in first-seen order, a record without a field gets a null cell.
    /// </summary>
    public static DumpTable FromRecords(string name, IEnumerable<IReadOnlyList<DumpField>> records, string? description = null)
    {
        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        var all = new List<IReadOnlyList<DumpField>>(records);
        var columns = new List<string>();
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (IReadOnlyList<DumpField> record in all)
        {
            foreach (DumpField field in record)
            {
                if (!index.ContainsKey(field.Name))
                {
                    index.Add(field.Name, columns.Count);
                    columns.Add(field.Name);
                }
            }
        }

        var table = new DumpTable(name, columns, description);
        foreach (IReadOnlyList<DumpField> record in all)
        {
            object?[] cells = new object?[columns.Count];
            foreach (DumpField field in record)
            {
                cells[index[field.Name]] = field.Value;
            }

            table.AddRow(cells);
        }

        return table;
    }
}
