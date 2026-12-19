using System;
using System.Collections.Generic;
using System.Text;

namespace RepoDevTools.Core;

/// <summary>How the game turns a curve value into the number it uses.</summary>
public enum ValueRounding
{
    /// <summary>Used as a float (a multiplier or weight).</summary>
    None,

    /// <summary><c>(int)value</c>: cut towards zero, like the enemy amounts.</summary>
    Truncate,

    /// <summary><c>Mathf.RoundToInt</c>: nearest, ties to even (2.5 -> 2, 3.5 -> 4), like the valuable amounts.</summary>
    RoundHalfToEven,
}

/// <summary>Which curve the game evaluates, and at which x; or a fixed value when no curve is used at that level.</summary>
public readonly struct CurvePick
{
    private CurvePick(string? curve, float x, float fixedValue)
    {
        Curve = curve;
        X = x;
        FixedValue = fixedValue;
    }

    /// <summary>Field name of the AnimationCurve, or null for a fixed value.</summary>
    public string? Curve { get; }

    public float X { get; }

    public float FixedValue { get; }

    public bool IsFixed => Curve is null;

    public static CurvePick Of(string curve, float x) => new CurvePick(curve ?? throw new ArgumentNullException(nameof(curve)), x, 0f);

    public static CurvePick Fixed(float value) => new CurvePick(null, 0f, value);
}

/// <summary>One derived per-level value: a game rule "at level n, read curve C at x".</summary>
public sealed class PerLevelColumn
{
    public PerLevelColumn(string name, string component, ValueRounding rounding, Func<int, CurvePick> pick, string meaning)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Component = component ?? throw new ArgumentNullException(nameof(component));
        Rounding = rounding;
        Pick = pick ?? throw new ArgumentNullException(nameof(pick));
        Meaning = meaning ?? throw new ArgumentNullException(nameof(meaning));
    }

    public string Name { get; }

    /// <summary>Game type that owns the curve field (<c>EnemyDirector</c>, <c>RoundDirector</c>, ...).</summary>
    public string Component { get; }

    public ValueRounding Rounding { get; }

    /// <summary>Maps <c>levelsCompleted</c> to the curve read at that level.</summary>
    public Func<int, CurvePick> Pick { get; }

    public string Meaning { get; }
}

/// <summary>
/// The game's rules for which difficulty curve is read at which level (game v0.5.4, from <c>EnemyDirector.AmountSetup</c>,
/// <c>RoundDirector.StartRound</c>, <c>ValuableDirector.SetupHost</c>, <c>LevelGenerator</c> module rarity), so the dump
/// can show the numbers a balancing mod actually changes, per level. Arena levels use other inputs and are not covered.
/// </summary>
public static class PerLevelPlan
{
    public const string EnemyDirector = "EnemyDirector";
    public const string RoundDirector = "RoundDirector";
    public const string ValuableDirector = "ValuableDirector";
    public const string LevelGenerator = "LevelGenerator";

    /// <summary>levelsCompleted 0..29: multiplier 3 reaches 1 at 29, after that nothing changes.</summary>
    public const int DefaultLastLevel = 29;

    private static readonly string[] _valuableSizes = { "tiny", "small", "medium", "big", "wide", "tall", "veryTall" };

    public static IReadOnlyList<PerLevelColumn> Columns { get; } = CreateColumns();

    /// <summary>
    /// One row per level 0..<paramref name="lastLevel"/>. <paramref name="evaluate"/> gets (component, curve field, x) and
    /// returns the curve value, or null when the component or curve is missing (the cell is then null).
    /// </summary>
    public static DumpTable BuildTable(int lastLevel, Func<string, string, float, float?> evaluate)
    {
        if (lastLevel < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lastLevel), lastLevel, "Must not be negative.");
        }

        if (evaluate is null)
        {
            throw new ArgumentNullException(nameof(evaluate));
        }

        var header = new List<string> { "levelsCompleted", "level shown", "m1", "m2", "m3" };
        foreach (PerLevelColumn column in Columns)
        {
            header.Add(column.Name);
        }

        var table = new DumpTable("per-level values (derived)", header, Describe());
        for (int level = 0; level <= lastLevel; level++)
        {
            var cells = new List<object?>
            {
                level,
                level + 1,
                DifficultyAxis.Multiplier1(level),
                DifficultyAxis.Multiplier2(level),
                DifficultyAxis.Multiplier3(level),
            };
            foreach (PerLevelColumn column in Columns)
            {
                CurvePick pick = column.Pick(level);
                float? value = pick.IsFixed ? pick.FixedValue : evaluate(column.Component, pick.Curve!, pick.X);
                cells.Add(Apply(column.Rounding, value));
            }

            table.AddRow(cells.ToArray());
        }

        return table;
    }

    /// <summary>Applies the game's conversion; integers come back as <see cref="int"/>, the rest as <see cref="float"/>.</summary>
    public static object? Apply(ValueRounding rounding, float? value)
    {
        if (value is null)
        {
            return null;
        }

        float v = value.Value;
        if (float.IsNaN(v) || float.IsInfinity(v) || rounding == ValueRounding.None)
        {
            return v;
        }

        double whole = rounding == ValueRounding.Truncate ? Math.Truncate(v) : Math.Round(v, MidpointRounding.ToEven);
        return (int)Math.Min(Math.Max(whole, int.MinValue), int.MaxValue);
    }

    private static string Describe()
    {
        var text = new StringBuilder(
            "Curve values the game reads at each level (levelsCompleted; the game shows it +1). m1..m3 = difficulty multipliers. ");
        foreach (PerLevelColumn column in Columns)
        {
            text.Append(column.Name).Append(": ").Append(column.Meaning).Append(". ");
        }

        return text.ToString().TrimEnd();
    }

    private static List<PerLevelColumn> CreateColumns()
    {
        var columns = new List<PerLevelColumn>();
        for (int danger = 1; danger <= 3; danger++)
        {
            columns.Add(new PerLevelColumn(
                $"enemies d{danger}",
                EnemyDirector,
                ValueRounding.Truncate,
                TwoPhase($"amountCurve{danger}_1", $"amountCurve{danger}_2"),
                $"danger-{danger} monsters picked (amountCurve{danger}_1 at m1, from level 10 amountCurve{danger}_2 at m2)"));
        }

        columns.Add(new PerLevelColumn(
            "despawn time x",
            EnemyDirector,
            ValueRounding.None,
            level => DifficultyAxis.Multiplier3(level) > 0f ? CurvePick.Of("despawnTimeCurve_2", DifficultyAxis.Multiplier3(level))
                : DifficultyAxis.Multiplier2(level) > 0f ? CurvePick.Of("despawnTimeCurve_1", DifficultyAxis.Multiplier2(level))
                : CurvePick.Fixed(1f),
            "multiplier on monster despawned time (1 before level 10, despawnTimeCurve_1 at m2, from level 20 despawnTimeCurve_2 at m3)"));

        columns.Add(new PerLevelColumn(
            "idle pause x",
            EnemyDirector,
            ValueRounding.None,
            level => CurvePick.Of("spawnIdlePauseCurve", DifficultyAxis.Multiplier1(level)),
            "multiplier on the 2-3 min grace period before monsters act (spawnIdlePauseCurve at m1)"));

        columns.Add(new PerLevelColumn(
            "haul goal x",
            RoundDirector,
            ValueRounding.None,
            TwoPhase("haulGoalCurve1", "haulGoalCurve2"),
            "quota = 0.7 x total valuable value in the level x this (haulGoalCurve1 at m1, from level 10 haulGoalCurve2 at m2)"));

        columns.Add(new PerLevelColumn(
            "value cap",
            ValuableDirector,
            ValueRounding.RoundHalfToEven,
            TwoPhase("totalMaxValueCurve1", "totalMaxValueCurve2"),
            "totalMaxValue (computed but not used by the spawner in v0.5.4)"));

        foreach (string size in _valuableSizes)
        {
            columns.Add(new PerLevelColumn(
                $"{size} max",
                ValuableDirector,
                ValueRounding.RoundHalfToEven,
                TwoPhase($"{size}MaxAmountCurve1", $"{size}MaxAmountCurve2"),
                $"max {size} valuables ({size}MaxAmountCurve1 at m1, from level 10 ...Curve2 at m2; the spawner stops at 50 in total)"));
        }

        for (int difficulty = 1; difficulty <= 3; difficulty++)
        {
            int captured = difficulty;
            columns.Add(new PerLevelColumn(
                $"module d{difficulty}",
                LevelGenerator,
                ValueRounding.None,
                level => CurvePick.Of($"DifficultyCurve{captured}", DifficultyAxis.Multiplier1(level)),
                $"weight of difficulty-{difficulty} modules in the level layout (DifficultyCurve{difficulty} at m1)"));
        }

        return columns;
    }

    /// <summary>The common rule: curve 1 at multiplier 1 until multiplier 2 starts (level 10), then curve 2 at multiplier 2.</summary>
    private static Func<int, CurvePick> TwoPhase(string curve1, string curve2) =>
        level => DifficultyAxis.Multiplier2(level) > 0f
            ? CurvePick.Of(curve2, DifficultyAxis.Multiplier2(level))
            : CurvePick.Of(curve1, DifficultyAxis.Multiplier1(level));
}
