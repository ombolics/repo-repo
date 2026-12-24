using System;
using System.Linq;

namespace DeathReplay.Core.Tests;

public sealed class MenuTests
{
    [Fact]
    public void Deaths_are_numbered_per_player()
    {
        var shelf = new ClipShelf<string>();
        shelf.Add("Anna", "a1", 10);
        shelf.Add("Bob", "b1", 10);
        shelf.Add("Anna", "a2", 10);

        var players = shelf.ByPlayer();

        Assert.Equal(new[] { "Anna", "Bob" }, players.Select(p => p[0].Player));
        Assert.Equal(new[] { 1, 2 }, players[0].Select(c => c.Number));
        Assert.Equal("a2", players[0][1].Clip);
    }

    [Fact]
    public void Dropping_the_oldest_clip_keeps_the_numbers()
    {
        var shelf = new ClipShelf<string>();
        shelf.Add("Anna", "a1", 2);
        shelf.Add("Anna", "a2", 2);
        shelf.Add("Anna", "a3", 2);

        Assert.Equal(new[] { 2, 3 }, shelf.Clips.Select(c => c.Number));
    }

    [Fact]
    public void Numbers_start_again_after_clearing()
    {
        var shelf = new ClipShelf<string>();
        shelf.Add("Anna", "a1", 2);
        shelf.Clear();
        shelf.Add("Anna", "a1", 2);

        Assert.Equal(1, Assert.Single(shelf.Clips).Number);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(6, 3)]
    [InlineData(20, 1)]
    [InlineData(1, 20)]
    public void Every_button_is_on_the_screen_and_none_overlap(int players, int deaths)
    {
        var layout = new MenuLayout(Enumerable.Repeat(deaths, players).ToArray(), 1600, 900);

        Assert.Equal((players * deaths) + 1, layout.Buttons.Count);
        for (int i = 0; i < layout.Buttons.Count; i++)
        {
            MenuBox box = layout.Buttons[i];
            Assert.True(Math.Abs(box.X) + (box.Width / 2) <= 800);
            Assert.True(Math.Abs(box.Y) + (box.Height / 2) <= 450);

            // The first button found at the middle is the button itself, so nothing lies over it.
            Assert.Equal(i, layout.ButtonAt(box.X, box.Y));
        }
    }

    [Fact]
    public void Pointing_beside_the_buttons_selects_nothing()
    {
        var layout = new MenuLayout(new[] { 2, 1 }, 1600, 900);

        Assert.Equal(-1, layout.ButtonAt(layout.Labels[0].X, layout.Labels[0].Y));
        Assert.Equal(-1, layout.ButtonAt(5000, 0));
    }

    [Fact]
    public void Without_deaths_there_is_nothing_to_press()
    {
        Assert.Empty(new MenuLayout(Array.Empty<int>(), 1600, 900).Buttons);
    }

    [Fact]
    public void Brightness_lifts_the_shadows_and_keeps_black_and_white()
    {
        byte[] table = BrightnessCurve.Create(2f);

        Assert.Equal(0, table[0]);
        Assert.Equal(255, table[255]);
        Assert.True(table[20] > 60);
        Assert.True(table[200] < 230);
    }

    [Fact]
    public void Brightness_of_one_changes_nothing_and_alpha_is_never_touched()
    {
        Assert.Equal(Enumerable.Range(0, 256).Select(i => (byte)i), BrightnessCurve.Create(1f));

        byte[] pixel = { 20, 20, 20, 20 };
        BrightnessCurve.Apply(BrightnessCurve.Create(2f), pixel, 4);
        Assert.True(pixel[0] > 20);
        Assert.Equal(20, pixel[3]);
    }
}
