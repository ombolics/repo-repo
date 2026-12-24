using System.Collections.Generic;

namespace MonsterKit;

/// <summary>What makes one monster different from the kit's medium monster. A mod has one of these per monster.</summary>
internal sealed class MonsterDefinition
{
    public MonsterDefinition(string name, string title)
    {
        Name = name;
        Title = title;
    }

    /// <summary>Letters and digits. Names the config file, the folder and the network channel, so it never changes after a release.</summary>
    public string Name { get; }

    /// <summary>Shown in the log.</summary>
    public string Title { get; }

    /// <summary>Defaults that differ from the kit's, by the setting's name in <see cref="MonsterConfig"/>.</summary>
    public Dictionary<string, object> Defaults { get; } = new Dictionary<string, object>();

    /// <summary>What it wants from a player before it attacks; needs <see cref="MonsterConfig.DemandEnabled"/>. Null = it just attacks.</summary>
    public IMonsterDemand? Demand { get; set; }

    /// <summary>
    /// Set = it is one of the game's own enemies: grabbed, hit and stunned like them, and picked for levels like them. Every
    /// player needs the mod then. Null = it exists only for the kit, and everything physical about it is imitated.
    /// </summary>
    public GameEnemySettings? GameEnemy { get; set; }

    /// <summary>
    /// The mod is nothing but this monster: it uses the plugin's own config file and folder instead of
    /// <c>GUID.Name.cfg</c> and <c>monsters/name/</c>.
    /// </summary>
    public bool IsWholeMod { get; set; }
}
