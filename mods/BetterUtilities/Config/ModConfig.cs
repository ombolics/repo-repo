using BepInEx.Configuration;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;
using UnityEngine;

namespace BetterUtilities.Config;

/// <summary>
/// All user-facing settings in one place. Keys are stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    private const string General = "General";
    private const string Decoy = "Decoy";
    private const string Structures = "Structures";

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

        StructuresEnabled = file.Bind(Structures, "Enabled", true, "The pop-up bridge and tower.");
        StructureSoundVolume = file.Bind(Structures, "SoundVolume", 1f, Range("Volume of the structures' sounds, for you only.", 0f, 1f));
        StructureCooldownSeconds = file.Bind(Structures, "CooldownSeconds", 180f, Range("Seconds until a player can build again; bridge and tower share it. The host's value counts for everyone.", 5f, 900f));
        StructureStandSeconds = file.Bind(Structures, "StandSeconds", 20f, Range("How long a structure stands before it falls apart. Host only.", 5f, StructureMessage.MaxSeconds));
        StructureNoiseRadius = file.Bind(Structures, "NoiseRadius", 12f, Range("Monsters within this distance hear it being built and falling, in metres. 0 makes it silent for them. Host only.", 0f, 60f));
        StructureBuildKey = file.Bind(Structures, "BuildKey", KeyCode.C, "Hold to aim, release to build. A short tap switches between bridge and tower. The right mouse button cancels.");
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

    public ConfigEntry<bool> StructuresEnabled { get; }

    /// <summary>The structures are switched on, and so is the whole mod.</summary>
    public bool AreStructuresOn => Enabled.Value && StructuresEnabled.Value;

    public ConfigEntry<float> StructureSoundVolume { get; }

    public ConfigEntry<float> StructureCooldownSeconds { get; }

    public ConfigEntry<float> StructureStandSeconds { get; }

    public ConfigEntry<float> StructureNoiseRadius { get; }

    public ConfigEntry<KeyCode> StructureBuildKey { get; }

    private static ConfigDescription Range(string text, float min, float max) =>
        new(text, new AcceptableValueRange<float>(min, max));
}
