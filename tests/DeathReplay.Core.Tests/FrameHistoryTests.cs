using System.Linq;

namespace DeathReplay.Core.Tests;

public sealed class FrameHistoryTests
{
    [Fact]
    public void Add_forgets_frames_older_than_the_window()
    {
        var history = new FrameHistory<int>(3);
        for (int i = 0; i <= 10; i++)
        {
            history.Add(i, i);
        }

        Assert.Equal(new[] { 7, 8, 9, 10 }, history.Between(0, 100).Select(f => f.Frame));
    }

    [Fact]
    public void Between_returns_only_the_asked_stretch()
    {
        var history = new FrameHistory<int>(100);
        for (int i = 0; i <= 10; i++)
        {
            history.Add(i, i);
        }

        Assert.Equal(new[] { 4, 5, 6 }, history.Between(4, 6).Select(f => f.Frame));
    }
}
