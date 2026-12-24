using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace VoiceSwap.Config;

/// <summary>What to do with the Huntsman's lobby-wide ("Global") aim sting while a voice plays.</summary>
internal enum AimGlobalMode
{
    /// <summary>Leave the vanilla global sting as it is.</summary>
    Vanilla,

    /// <summary>Mute the global layer; only the spatial voice is heard.</summary>
    Silent,

    /// <summary>Play the voice clip on the global layer too.</summary>
    Voice,
}

/// <summary>
/// All user-facing settings in one place. Every entry is bound once at startup; patches read
/// <c>Plugin.Settings.X.Value</c>. Keep keys stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    private const string GeneralSection = "General";
    private const string PrototypeSection = "Prototype";
    private const string TestingSection = "Testing";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(
            GeneralSection,
            "Enabled",
            true,
            "Master switch. Set to false to disable all behaviour of this mod.");

        PacksFolder = file.Bind(
            GeneralSection,
            "PacksFolder",
            Path.Combine(Paths.ConfigPath, "VoiceSwap"),
            "Folder whose sub-folders are voice packs. A pack is a folder with a pack.txt and .ogg files (Ogg Vorbis, ASCII names).");

        DisabledPacks = file.Bind(
            GeneralSection,
            "DisabledPacks",
            string.Empty,
            "Comma-separated pack folder names to skip, e.g. \"damu, shrek\".");

        VoiceVolume = file.Bind(
            GeneralSection,
            "VoiceVolume",
            1f,
            new ConfigDescription(
                "Multiplier on the vanilla volume of each replaced sound slot (result is capped at 1).",
                new AcceptableValueRange<float>(0f, 2f)));

        AimGlobal = file.Bind(
            PrototypeSection,
            "AimGlobal",
            AimGlobalMode.Vanilla,
            "What the Huntsman's global aim layer does when its aim sound is replaced. Vanilla, Silent or Voice.");

        SpawnMenuKey = file.Bind(
            TestingSection,
            "SpawnMenuKey",
            Key.F4,
            "Opens a list of the monsters with replaced voices; the digit keys spawn them. Host or singleplayer only. None = off.");
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<string> PacksFolder { get; }

    public ConfigEntry<string> DisabledPacks { get; }

    public ConfigEntry<float> VoiceVolume { get; }

    public ConfigEntry<AimGlobalMode> AimGlobal { get; }

    public ConfigEntry<Key> SpawnMenuKey { get; }

    public HashSet<string> DisabledPackSet()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in DisabledPacks.Value.Split(','))
        {
            var name = part.Trim();
            if (name.Length > 0)
            {
                set.Add(name);
            }
        }

        return set;
    }
}
