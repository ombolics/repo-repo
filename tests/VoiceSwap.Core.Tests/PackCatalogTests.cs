using System.IO;
using VoiceSwap.Core;
using Xunit;

namespace VoiceSwap.Core.Tests;

public class PackCatalogTests
{
    private static readonly string _own = Path.Combine("config", "VoiceSwap");
    private static readonly string _installed = Path.Combine("plugins", "author-Mod", "voicepacks");

    [Fact]
    public void The_players_own_packs_come_before_installed_ones()
    {
        var order = PackCatalog.Order(
            new[] { Path.Combine(_own, "zed") },
            new[] { Path.Combine(_installed, "beta"), Path.Combine(_installed, "alpha") });

        Assert.Equal(
            new[] { Path.Combine(_own, "zed"), Path.Combine(_installed, "alpha"), Path.Combine(_installed, "beta") },
            order);
    }

    [Fact]
    public void An_own_pack_replaces_the_installed_pack_of_the_same_name()
    {
        var order = PackCatalog.Order(
            new[] { Path.Combine(_own, "Brandon") },
            new[] { Path.Combine(_installed, "brandon") });

        Assert.Equal(new[] { Path.Combine(_own, "Brandon") }, order);
    }

    [Fact]
    public void Only_folders_directly_under_voicepacks_count_as_installed_packs()
    {
        Assert.True(PackCatalog.IsInstalledPack(Path.Combine(_installed, "brandon")));
        Assert.False(PackCatalog.IsInstalledPack(Path.Combine("plugins", "other-Mod", "data")));
    }
}
