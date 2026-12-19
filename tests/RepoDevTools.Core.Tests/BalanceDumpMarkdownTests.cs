namespace RepoDevTools.Core.Tests;

public sealed class BalanceDumpMarkdownTests
{
    private readonly string _markdown = BalanceDumpMarkdown.Write(BalanceDumpJsonTests.SampleDump());

    [Fact]
    public void Curves_get_one_column_per_sample()
    {
        Assert.Contains("| curve | keys | x=0 | x=0.5 | x=1 |", _markdown);
        Assert.Contains("| amountCurve1_1 | 2 | 1 | 2 | 3 |", _markdown);
    }

    [Fact]
    public void Curve_keys_are_listed_as_time_value_pairs()
    {
        Assert.Contains("- `amountCurve1_1`: (0, 1) (1, 3)", _markdown);
    }

    [Fact]
    public void Cells_have_pipes_escaped_and_line_breaks_removed()
    {
        Assert.Contains("| Enemy \"Quoted\" \\| piped line | null |  |", _markdown);
    }

    [Fact]
    public void Missing_components_are_marked()
    {
        Assert.Contains("## ShopManager\n\nnot in this scene\n\nNot found in this scene.", _markdown);
    }

    [Theory]
    [InlineData(0.123456f, "0.1235")]
    [InlineData(2f, "2")]
    [InlineData(float.PositiveInfinity, "Infinity")]
    public void Text_rounds_floats_to_four_decimals(float value, string expected)
    {
        Assert.Equal(expected, BalanceDumpMarkdown.Text(value));
    }

    [Fact]
    public void Text_joins_sequences()
    {
        Assert.Equal("a, b", BalanceDumpMarkdown.Text(new[] { "a", "b" }));
    }
}
