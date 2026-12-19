using BepInEx.Configuration;
using UnityEngine;

namespace Events.Config;

/// <summary>
/// All user-facing settings in one place. Keys are stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    private const string General = "General";
    private const string Geyser = "Geyser";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(General, "Enabled", true, "Master switch. Set to false to disable all events.");

        TriggerKey = file.Bind(
            Geyser,
            "TriggerKey",
            KeyCode.F9,
            "Host only. Starts the geyser at your position (greybox stand-in for the future fountain). KeyCode.None disables the key.");

        DurationSeconds = file.Bind(Geyser, "DurationSeconds", 45f, Range("Time the squad has to catch the loot. Items rain down during this time and are destroyed when they hit the ground.", 10f, 300f));
        GraceSeconds = file.Bind(Geyser, "GraceSeconds", 1.5f, Range("Extra time after the countdown so the carts' counter can catch up.", 0f, 5f));
        CatchRatio = file.Bind(Geyser, "CatchRatio", 0.4f, Range("Share of the thrown value that must be in carts to win.", 0.1f, 1f));
        SupplyShareOfLevel = file.Bind(Geyser, "SupplyShareOfLevel", 0.2f, Range("Total value of the thrown loot as a share of the level's total valuables value. The loot is real money: keep it small.", 0.01f, 0.5f));
        ItemValue = file.Bind(Geyser, "ItemValue", 100, new ConfigDescription("Value of each thrown item, in dollars. Many cheap items spread out better than a few valuable ones.", new AcceptableValueRange<int>(100, 20000)));
        MaxItems = file.Bind(Geyser, "MaxItems", 80, new ConfigDescription("Most items one geyser throws (keeps physics cheap).", new AcceptableValueRange<int>(1, 80)));
        IncludeSmallItems = file.Bind(Geyser, "IncludeSmallItems", false, "Also throw 'small' valuables. By default only the tiny ones are thrown.");
        MinRadius = file.Bind(Geyser, "MinRadius", 4f, Range("Nearest landing distance from the geyser, in metres.", 0f, 30f));
        MaxRadius = file.Bind(Geyser, "MaxRadius", 20f, Range("Farthest landing distance from the geyser, in metres.", 2f, 40f));
        LaunchSpeedUp = file.Bind(Geyser, "LaunchSpeedUp", 5f, Range("Upward launch speed in m/s: how high the items fly.", 2f, 15f));

        FallGravityScale = file.Bind(Geyser, "FallGravityScale", 0.3f, Range("Gravity on the thrown items: 1 is normal, lower is a slower fall (easier to catch).", 0.05f, 1f));
        ThrowWindowShare = file.Bind(Geyser, "ThrowWindowShare", 0.8f, Range("Share of the countdown during which new items are thrown. The rest is for catching the last ones.", 0.2f, 1f));

        PunishmentMonsters = file.Bind(Geyser, "PunishmentMonsters", 3, new ConfigDescription("Monsters that spawn when the squad fails. 0 disables the punishment.", new AcceptableValueRange<int>(0, 12)));
        PunishmentPerLevel = file.Bind(Geyser, "PunishmentPerLevel", 0.5f, Range("Extra monsters per completed level.", 0f, 3f));
        PunishmentStaggerSeconds = file.Bind(Geyser, "PunishmentStaggerSeconds", 2f, Range("Seconds between two monster spawns.", 0f, 10f));
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<KeyCode> TriggerKey { get; }

    public ConfigEntry<float> DurationSeconds { get; }

    public ConfigEntry<float> GraceSeconds { get; }

    public ConfigEntry<float> CatchRatio { get; }

    public ConfigEntry<float> SupplyShareOfLevel { get; }

    public ConfigEntry<int> ItemValue { get; }

    public ConfigEntry<int> MaxItems { get; }

    public ConfigEntry<bool> IncludeSmallItems { get; }

    public ConfigEntry<float> MinRadius { get; }

    public ConfigEntry<float> MaxRadius { get; }

    public ConfigEntry<float> LaunchSpeedUp { get; }

    public ConfigEntry<float> FallGravityScale { get; }

    public ConfigEntry<float> ThrowWindowShare { get; }

    public ConfigEntry<int> PunishmentMonsters { get; }

    public ConfigEntry<float> PunishmentPerLevel { get; }

    public ConfigEntry<float> PunishmentStaggerSeconds { get; }

    private static ConfigDescription Range(string text, float min, float max) =>
        new(text, new AcceptableValueRange<float>(min, max));
}
