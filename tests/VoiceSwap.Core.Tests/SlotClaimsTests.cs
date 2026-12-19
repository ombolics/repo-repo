namespace VoiceSwap.Core.Tests;

public sealed class SlotClaimsTests
{
    private static PackRule Rule(string type = "EnemyHunter", string field = "soundHurt") =>
        new(type, field, new[] { "x" }, 1);

    [Fact]
    public void TryClaim_gives_a_free_slot_to_the_first_pack()
    {
        var claims = new SlotClaims();

        Assert.True(claims.TryClaim(Rule(), "brandon", out var owner));
        Assert.Equal("brandon", owner);
    }

    [Fact]
    public void TryClaim_refuses_a_second_pack_and_names_the_owner()
    {
        var claims = new SlotClaims();
        claims.TryClaim(Rule(), "brandon", out _);

        Assert.False(claims.TryClaim(Rule(), "damu", out var owner));
        Assert.Equal("brandon", owner);
    }

    [Fact]
    public void TryClaim_lets_different_slots_belong_to_different_packs()
    {
        var claims = new SlotClaims();

        Assert.True(claims.TryClaim(Rule(field: "soundHurt"), "brandon", out _));
        Assert.True(claims.TryClaim(Rule(field: "soundDeath"), "damu", out _));
    }
}
