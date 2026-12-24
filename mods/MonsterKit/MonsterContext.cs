using BepInEx.Logging;

namespace MonsterKit;

/// <summary>What every part of one monster needs: its settings, its folder, its log and its network channel.</summary>
internal sealed class MonsterContext
{
    public MonsterContext(MonsterDefinition definition, MonsterConfig config, ManualLogSource log, string directory, int channel)
    {
        Definition = definition;
        Config = config;
        Log = log;
        Directory = directory;
        Channel = channel;
    }

    public MonsterDefinition Definition { get; }

    public MonsterConfig Config { get; }

    public ManualLogSource Log { get; }

    /// <summary>Holds the AssetBundle and the sound folder.</summary>
    public string Directory { get; }

    public int Channel { get; }
}
