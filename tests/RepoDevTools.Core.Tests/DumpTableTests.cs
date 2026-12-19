using System;

namespace RepoDevTools.Core.Tests;

public sealed class DumpTableTests
{
    [Fact]
    public void FromRecords_unions_columns_in_first_seen_order_and_leaves_missing_cells_null()
    {
        DumpField[] older = { new DumpField("name", "Enemy - Duck"), new DumpField("chance", 50f) };
        DumpField[] newer = { new DumpField("name", "Enemy - Tick"), new DumpField("runsPlayed", 2), new DumpField("chance", 80f) };

        DumpTable table = DumpTable.FromRecords("setups", new[] { older, newer });

        Assert.Equal(new[] { "name", "chance", "runsPlayed" }, table.Columns);
        Assert.Equal(new object?[] { "Enemy - Duck", 50f, null }, table.Rows[0]);
        Assert.Equal(new object?[] { "Enemy - Tick", 80f, 2 }, table.Rows[1]);
    }

    [Fact]
    public void AddRow_rejects_a_row_with_the_wrong_number_of_cells()
    {
        var table = new DumpTable("t", new[] { "a", "b" });

        Assert.Throws<ArgumentException>(() => table.AddRow(1));
    }
}
