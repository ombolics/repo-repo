using System.Linq;

namespace DeathReplay.Core.Tests;

public sealed class NeonFlickerTests
{
    [Fact]
    public void The_sign_is_bright_most_of_the_time_but_does_stutter()
    {
        float[] samples = Enumerable.Range(0, 6000).Select(i => NeonFlicker.Brightness(i * 0.01, 3)).ToArray();

        Assert.All(samples, s => Assert.InRange(s, 0f, 1f));
        Assert.InRange(samples.Count(s => s < 0.5f) / 6000.0, 0.01, 0.15);
    }

    [Fact]
    public void Arrows_light_up_in_order_with_a_pause()
    {
        Assert.Equal(new[] { 0, 1, 2, 3, 0 }, Enumerable.Range(0, 5).Select(i => NeonFlicker.LitArrow((i * 0.25) + 0.01, 3)));
        Assert.Equal(-1, NeonFlicker.LitArrow(1, 0));
    }

    [Fact]
    public void The_loose_letter_is_sometimes_off()
    {
        bool[] lit = Enumerable.Range(0, 700).Select(i => NeonFlicker.LooseLetterLit(i * 0.01)).ToArray();

        Assert.Contains(true, lit);
        Assert.Contains(false, lit);
    }
}
