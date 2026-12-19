namespace VoiceSwap.Core.Tests;

public sealed class ModRulesTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsActive_follows_the_enabled_setting(bool enabled)
    {
        Assert.Equal(enabled, ModRules.IsActive(enabled));
    }
}
