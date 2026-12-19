using System.Collections.Generic;
using System.Linq;

namespace RepoDevTools.Core.Tests;

public sealed class PerLevelPlanTests
{
    private static PerLevelColumn Column(string name) => PerLevelPlan.Columns.Single(c => c.Name == name);

    [Fact]
    public void Enemy_amounts_read_curve_1_at_multiplier_1_up_to_level_9()
    {
        CurvePick pick = Column("enemies d3").Pick(9);

        Assert.Equal("amountCurve3_1", pick.Curve);
        Assert.Equal(1f, pick.X);
    }

    [Fact]
    public void Enemy_amounts_switch_to_curve_2_at_multiplier_2_from_level_10()
    {
        CurvePick pick = Column("enemies d1").Pick(10);

        Assert.Equal("amountCurve1_2", pick.Curve);
        Assert.Equal(0.1f, pick.X);
    }

    [Theory]
    [InlineData(9, null, 0f)]
    [InlineData(10, "despawnTimeCurve_1", 0.1f)]
    [InlineData(19, "despawnTimeCurve_1", 1f)]
    [InlineData(20, "despawnTimeCurve_2", 0.1f)]
    public void Despawn_time_is_fixed_before_level_10_then_uses_curve_1_then_curve_2_from_level_20(int level, string? curve, float x)
    {
        CurvePick pick = Column("despawn time x").Pick(level);

        Assert.Equal(curve, pick.Curve);
        if (curve is null)
        {
            Assert.Equal(1f, pick.FixedValue);
        }
        else
        {
            Assert.Equal(x, pick.X);
        }
    }

    [Fact]
    public void Module_weights_always_use_multiplier_1()
    {
        CurvePick pick = Column("module d2").Pick(25);

        Assert.Equal("DifficultyCurve2", pick.Curve);
        Assert.Equal(1f, pick.X);
    }

    [Fact]
    public void Every_column_names_its_game_component()
    {
        string[] known = { PerLevelPlan.EnemyDirector, PerLevelPlan.RoundDirector, PerLevelPlan.ValuableDirector, PerLevelPlan.LevelGenerator };

        Assert.All(PerLevelPlan.Columns, c => Assert.Contains(c.Component, known));
    }

    [Theory]
    [InlineData(ValueRounding.Truncate, 2.9f, 2)]
    [InlineData(ValueRounding.Truncate, -0.5f, 0)]
    [InlineData(ValueRounding.RoundHalfToEven, 2.5f, 2)]
    [InlineData(ValueRounding.RoundHalfToEven, 3.5f, 4)]
    [InlineData(ValueRounding.RoundHalfToEven, 3.4f, 3)]
    public void Apply_converts_to_int_like_the_game(ValueRounding rounding, float value, int expected)
    {
        Assert.Equal(expected, PerLevelPlan.Apply(rounding, value));
    }

    [Fact]
    public void Apply_keeps_floats_and_missing_values()
    {
        Assert.Equal(0.75f, PerLevelPlan.Apply(ValueRounding.None, 0.75f));
        Assert.Null(PerLevelPlan.Apply(ValueRounding.Truncate, null));
    }

    [Fact]
    public void BuildTable_has_one_row_per_level_and_evaluates_each_pick()
    {
        var calls = new List<(string Component, string Curve, float X)>();
        DumpTable table = PerLevelPlan.BuildTable(12, (component, curve, x) =>
        {
            calls.Add((component, curve, x));
            return x * 10f;
        });

        Assert.Equal(13, table.Rows.Count);
        Assert.Equal(new[] { "levelsCompleted", "level shown", "m1", "m2", "m3" }, table.Columns.Take(5));

        int danger1 = table.Columns.ToList().IndexOf("enemies d1");
        Assert.Equal(3, table.Rows[3][danger1]);          // amountCurve1_1 at 3/9 -> 3.33 -> truncated
        Assert.Equal(2, table.Rows[11][danger1]);         // amountCurve1_2 at 0.2 -> 2
        Assert.Equal(12, table.Rows[11][1]);              // level shown = levelsCompleted + 1
        Assert.Contains(calls, c => c.Component == PerLevelPlan.RoundDirector && c.Curve == "haulGoalCurve2");
    }

    [Fact]
    public void BuildTable_leaves_missing_curves_empty()
    {
        DumpTable table = PerLevelPlan.BuildTable(0, (_, _, _) => null);

        int haul = table.Columns.ToList().IndexOf("haul goal x");
        int despawn = table.Columns.ToList().IndexOf("despawn time x");
        Assert.Null(table.Rows[0][haul]);
        Assert.Equal(1f, table.Rows[0][despawn]);         // fixed value, no curve needed
    }
}
