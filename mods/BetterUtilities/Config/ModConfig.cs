using BepInEx.Configuration;
using BetterUtilities.Core.Decoy;
using UnityEngine;

namespace BetterUtilities.Config;

/// <summary>
/// All user-facing settings in one place. Keys are stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    private const string General = "General";
    private const string Decoy = "Decoy";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(General, "Enabled", true, "Master switch. Set to false to disable the mod without uninstalling it.");

        DecoyEnabled = file.Bind(Decoy, "Enabled", true, "The throwable decoy.");
        DecoySoundVolume = file.Bind(Decoy, "SoundVolume", 1f, Range("Volume of the decoy's sounds, for you only.", 0f, 1f));

        DecoyCooldownSeconds = file.Bind(Decoy, "CooldownSeconds", 120f, Range("Seconds until a player can throw the next decoy. The host's value counts for everyone.", 5f, 900f));
        DecoyLureRadius = file.Bind(Decoy, "LureRadius", 18f, Range("Monsters within this distance of the decoy come for it, in metres. Host only.", 3f, 60f));
        DecoyLureSeconds = file.Bind(Decoy, "LureSeconds", 12f, Range("How long the decoy makes noise. Host only.", 2f, 60f));
        DecoySmashSeconds = file.Bind(Decoy, "SmashSeconds", 3f, Range("How long monsters need at the decoy to break it. 0 makes it unbreakable. Host only.", 0f, 30f));

        DecoyThrowKey = file.Bind(Decoy, "ThrowKey", KeyCode.F, "Hold to aim, release to throw. The right mouse button cancels.");
        DecoyThrowSpeed = file.Bind(Decoy, "ThrowSpeed", 10f, Range("Launch speed in m/s: how far you throw.", 4f, ThrowGate.MaxSpeed));
        DecoyThrowLift = file.Bind(Decoy, "ThrowLift", 12f, Range("How far above your line of sight the throw starts, in degrees.", 0f, 45f));
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<bool> DecoyEnabled { get; }

    /// <summary>The decoy is switched on, and so is the whole mod.</summary>
    public bool IsDecoyOn => Enabled.Value && DecoyEnabled.Value;

    public ConfigEntry<float> DecoySoundVolume { get; }

    public ConfigEntry<float> DecoyCooldownSeconds { get; }

    public ConfigEntry<float> DecoyLureRadius { get; }

    public ConfigEntry<float> DecoyLureSeconds { get; }

    public ConfigEntry<float> DecoySmashSeconds { get; }

    public ConfigEntry<KeyCode> DecoyThrowKey { get; }

    public ConfigEntry<float> DecoyThrowSpeed { get; }

    public ConfigEntry<float> DecoyThrowLift { get; }

    private static ConfigDescription Range(string text, float min, float max) =>
        new(text, new AcceptableValueRange<float>(min, max));
}
