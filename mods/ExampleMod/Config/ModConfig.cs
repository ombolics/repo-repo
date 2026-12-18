using BepInEx.Configuration;
using ExampleMod.Core;

namespace ExampleMod.Config;

/// <summary>
/// All user-facing settings in one place. Every entry is bound once at startup; patches read
/// <c>Plugin.Settings.X.Value</c>. Keep keys stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    private const string GeneralSection = "General";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(
            GeneralSection,
            "Enabled",
            true,
            "Master switch. Set to false to disable all behaviour of this mod.");

        ValueMultiplier = file.Bind(
            GeneralSection,
            "ValueMultiplier",
            1f,
            new ConfigDescription(
                "Example multiplier applied by the mod. 1 means no change.",
                new AcceptableValueRange<float>(ValueScaler.MinMultiplier, ValueScaler.MaxMultiplier)));
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<float> ValueMultiplier { get; }
}
