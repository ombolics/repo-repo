namespace RepoDevTools.Core.Tests;

public sealed class DumpFileNameTests
{
    [Fact]
    public void Build_combines_version_padded_level_and_level_name()
    {
        Assert.Equal("balance_v0.5.4_L03_Level-Manor", DumpFileName.Build("v0.5.4", 3, "Level - Manor"));
    }

    [Fact]
    public void Build_falls_back_when_parts_are_missing()
    {
        Assert.Equal("balance_unknown-version_L00_no-level", DumpFileName.Build(null, -1, "  "));
    }

    [Theory]
    [InlineData("a/b\\c:d", "a-b-c-d")]
    [InlineData("..", "x")]
    [InlineData("Level -- Ä", "Level")]
    public void Clean_keeps_only_safe_characters(string text, string expected)
    {
        Assert.Equal(expected, DumpFileName.Clean(text, "x"));
    }
}
