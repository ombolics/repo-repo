using System;
using System.Linq;

namespace VoiceSwap.Core.Tests;

public sealed class SpawnMenuTests
{
    private static SpawnMenu Opened(params string[] names)
    {
        var menu = new SpawnMenu();
        menu.Open(names);
        return menu;
    }

    [Fact]
    public void Pick_follows_the_sorted_list_without_repeats()
    {
        SpawnMenu menu = Opened("Trudge", "Chef", "Trudge");

        Assert.Equal("Chef", menu.Pick(1));
        Assert.Equal("Trudge", menu.Pick(2));
        Assert.Null(menu.Pick(3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10)]
    public void Pick_ignores_digits_that_are_no_line(int digit) => Assert.Null(Opened("Chef").Pick(digit));

    [Fact]
    public void Pick_does_nothing_while_the_menu_is_closed()
    {
        SpawnMenu menu = Opened("Chef");
        menu.Close();

        Assert.False(menu.IsOpen);
        Assert.Null(menu.Pick(1));
    }

    [Fact]
    public void Open_keeps_one_monster_per_digit_key()
    {
        SpawnMenu menu = Opened(Enumerable.Range(0, 12).Select(i => $"Monster {i:00}").ToArray());

        Assert.Equal("Monster 08", menu.Pick(9));
        Assert.DoesNotContain("Monster 09", menu.Text("F4"), StringComparison.Ordinal);
    }

    [Fact]
    public void Text_numbers_the_monsters_and_names_the_close_key()
    {
        string text = Opened("Trudge", "Chef").Text("F4");

        Assert.Contains("1  Chef", text, StringComparison.Ordinal);
        Assert.Contains("2  Trudge", text, StringComparison.Ordinal);
        Assert.Contains("F4  close", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Text_says_so_when_there_is_nothing_to_spawn() =>
        Assert.Contains("No monster", Opened().Text("F4"), StringComparison.Ordinal);
}
