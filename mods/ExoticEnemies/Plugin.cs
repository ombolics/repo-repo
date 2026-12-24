using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using ExoticEnemies.Config;
using ExoticEnemies.Diagnostics;
using ExoticEnemies.Singing;
using MonsterKit;
using UnityEngine;

namespace ExoticEnemies;

/// <summary>Composition root: binds config, starts the song stage, the monsters and the rendering diagnostics.</summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public sealed class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;

    internal static ModConfig Settings { get; private set; } = null!;

    private void Awake()
    {
        Log = Logger;

        // Keep the plugin object alive when the game swaps scenes (common safeguard in Unity BepInEx mods).
        gameObject.transform.parent = null;
        gameObject.hideFlags = HideFlags.HideAndDontSave;

        Settings = new ModConfig(Config);
        SongStage stage = gameObject.AddComponent<SongStage>();
        Monsters.Caroler.Definition.Demand = new SongDemand(stage);
        IReadOnlyList<MonsterRunner> monsters = MonsterHost.Start(this, HasModel(Monsters.TestMonster.Definition)
            ? new[] { Monsters.Caroler.Definition, Monsters.TestMonster.Definition }
            : new[] { Monsters.Caroler.Definition });

        // The probe looks at whichever monster is there.
        gameObject.AddComponent<OcclusionProbe>()
            .Initialize(Config, () => monsters.Select(m => m.Instance).FirstOrDefault(model => model != null));
        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded. {Settings.SingKey.Value} starts a song to practise.");
    }

    // The test monster's model is not part of the released package; without it, its keys would only log errors.
    private bool HasModel(MonsterDefinition monster)
    {
        string name = monster.Name.ToLowerInvariant();
        return File.Exists(Path.Combine(Path.GetDirectoryName(Info.Location) ?? string.Empty, "monsters", name, name));
    }
}
