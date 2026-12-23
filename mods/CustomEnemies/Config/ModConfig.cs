using System.Collections.Generic;
using BepInEx.Configuration;
using CustomEnemies.Core.Singing;
using UnityEngine;

namespace CustomEnemies.Config;

/// <summary>The mod's own settings, all about singing. Each monster has a config file of its own (see <c>MonsterKit</c>).</summary>
internal sealed class ModConfig
{
    private readonly Dictionary<string, ConfigEntry<bool>> _songs = new();

    public ModConfig(ConfigFile file)
    {
        SingingEnabled = file.Bind("Singing", "Enabled", true, "Off: the practice key does nothing, and songs that the host starts are ignored on this machine.");
        SingKey = file.Bind("Keys", "SingKey", KeyCode.F8, "Starts the song. Pressed again: stops it, or closes the result.");
        Threshold = file.Bind("Judge", "Threshold", 0.55f,
            new ConfigDescription("Score (0 to 1) the singing has to reach. Lower = more forgiving.",
                new AcceptableValueRange<float>(0f, 1f)));
        Patience = file.Bind("Judge", "Patience", 3f,
            new ConfigDescription("Seconds the score may stay under the threshold before the monster would attack.",
                new AcceptableValueRange<float>(0f, 30f)));
        Tempo = file.Bind("Song", "Tempo", 0.9f,
            new ConfigDescription("Speed of the songs: 1 = as written, lower = slower.",
                new AcceptableValueRange<float>(0.4f, 1.5f)));
        Silence = file.Bind("Microphone", "Silence", 0.004f,
            new ConfigDescription("Input level (0 to 1) under which the microphone counts as silent. Raise it if background noise " +
                "shows up as singing.", new AcceptableValueRange<float>(0f, 0.2f)));
        foreach (Melody song in SongLibrary.All)
        {
            _songs[song.Id] = file.Bind("Songs", song.Id, true, $"The song '{song.Title}' may come up.");
        }
    }

    public bool IsSongEnabled(string id) => _songs.TryGetValue(id, out ConfigEntry<bool>? entry) && entry.Value;

    public ConfigEntry<bool> SingingEnabled { get; }

    public ConfigEntry<KeyCode> SingKey { get; }

    public ConfigEntry<float> Threshold { get; }

    public ConfigEntry<float> Patience { get; }

    public ConfigEntry<float> Tempo { get; }

    public ConfigEntry<float> Silence { get; }
}
