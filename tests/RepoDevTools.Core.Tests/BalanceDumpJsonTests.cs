using System;
using System.Globalization;
using System.Text.Json;

namespace RepoDevTools.Core.Tests;

public sealed class BalanceDumpJsonTests
{
    internal static BalanceDump SampleDump()
    {
        var dump = new BalanceDump("R.E.P.O. v0.5.4 balance dump");
        dump.Context.Add(new DumpField("gameVersion", "v0.5.4"));
        dump.Context.Add(new DumpField("levelsCompleted", 3));
        dump.Context.Add(new DumpField("multiplayer", false));

        var table = new DumpTable("enemiesDifficulty1", new[] { "name", "rarityPreset.chance", "spawnObjects" });
        table.AddRow("Enemy - Duck", 100f, new[] { "Enemy - Duck" });
        table.AddRow("Enemy \"Quoted\" | piped\nline", null, Array.Empty<string>());
        dump.Tables.Add(table);

        var director = new ComponentDump("EnemyDirector");
        director.Curves.Add(new CurveDump(
            "amountCurve1_1",
            new[] { new CurveKey(0f, 1f, 0f, float.PositiveInfinity), new CurveKey(1f, 3f, float.NegativeInfinity, 0f) },
            new[] { new CurveSample(0f, 1f), new CurveSample(0.5f, 2f), new CurveSample(1f, 3f) }));
        director.Fields.Add(new DumpField("despawnedDecreaseMinutes", 3.5f));
        dump.Components.Add(director);
        dump.Components.Add(new ComponentDump("ShopManager") { Found = false, Note = "not in this scene" });
        return dump;
    }

    [Fact]
    public void Write_produces_valid_json_with_every_section()
    {
        using JsonDocument doc = JsonDocument.Parse(BalanceDumpJson.Write(SampleDump()));
        JsonElement root = doc.RootElement;

        Assert.Equal("v0.5.4", root.GetProperty("context").GetProperty("gameVersion").GetString());
        Assert.Equal(3, root.GetProperty("context").GetProperty("levelsCompleted").GetInt32());
        Assert.False(root.GetProperty("context").GetProperty("multiplayer").GetBoolean());

        JsonElement table = root.GetProperty("tables")[0];
        Assert.Equal("Enemy - Duck", table.GetProperty("rows")[0][2][0].GetString());
        Assert.Equal("Enemy \"Quoted\" | piped\nline", table.GetProperty("rows")[1][0].GetString());
        Assert.Equal(JsonValueKind.Null, table.GetProperty("rows")[1][1].ValueKind);

        JsonElement curve = root.GetProperty("components")[0].GetProperty("curves")[0];
        Assert.Equal(0.5, curve.GetProperty("samples")[1][0].GetDouble());
        Assert.Equal(3.5, root.GetProperty("components")[0].GetProperty("fields").GetProperty("despawnedDecreaseMinutes").GetDouble());
        Assert.False(root.GetProperty("components")[1].GetProperty("found").GetBoolean());
    }

    [Fact]
    public void Write_turns_infinite_tangents_into_strings()
    {
        using JsonDocument doc = JsonDocument.Parse(BalanceDumpJson.Write(SampleDump()));
        JsonElement keys = doc.RootElement.GetProperty("components")[0].GetProperty("curves")[0].GetProperty("keys");

        Assert.Equal("Infinity", keys[0].GetProperty("outTangent").GetString());
        Assert.Equal("-Infinity", keys[1].GetProperty("inTangent").GetString());
    }

    [Fact]
    public void Write_uses_a_dot_as_decimal_point_whatever_the_culture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            string json = BalanceDumpJson.Write(SampleDump());

            Assert.Contains("\"despawnedDecreaseMinutes\": 3.5", json);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Write_escapes_control_characters()
    {
        var dump = new BalanceDump("t");
        dump.Context.Add(new DumpField("bell", "a\u0007b"));

        Assert.Contains("\"a\\u0007b\"", BalanceDumpJson.Write(dump));
    }
}
