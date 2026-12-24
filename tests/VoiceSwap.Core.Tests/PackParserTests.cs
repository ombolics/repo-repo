namespace VoiceSwap.Core.Tests;

public sealed class PackParserTests
{
    [Fact]
    public void Parse_reads_one_rule_with_several_clips()
    {
        var result = PackParser.Parse("EnemyTumblerAnim.sfxNotice = reggel_ota_fozok, nahogymar");

        var rule = Assert.Single(result.Rules);
        Assert.Empty(result.Errors);
        Assert.Equal("EnemyTumblerAnim", rule.ComponentType);
        Assert.Equal("sfxNotice", rule.Field);
        Assert.Equal(new[] { "reggel_ota_fozok", "nahogymar" }, rule.Clips);
        Assert.Equal("EnemyTumblerAnim.sfxNotice", rule.SlotKey);
    }

    [Fact]
    public void Parse_ignores_blank_lines_and_comments_and_handles_windows_line_endings()
    {
        var text = "# a pack\r\n\r\nEnemyHunter.soundHurt = a   # trailing comment\r\n   # indented comment\r\nEnemyHunter.soundDeath = b\r\n";

        var result = PackParser.Parse(text);

        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Rules.Count);
        Assert.Equal(3, result.Rules[0].Line);
        Assert.Equal(new[] { "a" }, result.Rules[0].Clips);
    }

    [Theory]
    [InlineData("no equals sign")]
    [InlineData("OnlyType = a")]
    [InlineData(".field = a")]
    [InlineData("Type. = a")]
    [InlineData("A.B.C = a")]
    [InlineData("Type.field = ")]
    [InlineData("Type.field = , ,")]
    [InlineData("1Type.field = a")]
    [InlineData("Ty pe.field = a")]
    public void Parse_rejects_malformed_lines_and_reports_them(string line)
    {
        var result = PackParser.Parse(line);

        Assert.Empty(result.Rules);
        Assert.Single(result.Errors);
    }

    [Theory]
    [InlineData("kalácsképu")]
    [InlineData("with space")]
    [InlineData("clip.ogg")]
    [InlineData("a/b")]
    public void Parse_rejects_clip_names_that_are_not_plain_ascii_names(string clip)
    {
        var result = PackParser.Parse("Type.field = " + clip);

        Assert.Empty(result.Rules);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Parse_keeps_the_good_clips_of_a_line_that_also_has_a_bad_one()
    {
        var result = PackParser.Parse("Type.field = good, bad name, also_good");

        var rule = Assert.Single(result.Rules);
        Assert.Equal(new[] { "good", "also_good" }, rule.Clips);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Parse_drops_repeated_clip_names_within_a_line()
    {
        var result = PackParser.Parse("Type.field = a, b, a");

        Assert.Equal(new[] { "a", "b" }, Assert.Single(result.Rules).Clips);
    }

    [Fact]
    public void Parse_keeps_the_first_rule_when_a_slot_is_set_twice()
    {
        var result = PackParser.Parse("Type.field = first\nType.field = second");

        Assert.Equal(new[] { "first" }, Assert.Single(result.Rules).Clips);
        Assert.Single(result.Errors);
    }

    [Fact]
    public void Parse_of_null_or_empty_text_gives_nothing()
    {
        Assert.Empty(PackParser.Parse(null!).Rules);
        Assert.Empty(PackParser.Parse("").Rules);
    }
}
