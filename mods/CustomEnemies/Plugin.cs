using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using CustomEnemies.Config;
using CustomEnemies.Diagnostics;
using CustomEnemies.Singing;
using MonsterKit;
using UnityEngine;

namespace CustomEnemies;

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
        IReadOnlyList<MonsterRunner> monsters =
            MonsterHost.Start(this, Monsters.Caroler.Definition, Monsters.TestMonster.Definition);

        // The probe looks at whichever monster is there.
        gameObject.AddComponent<OcclusionProbe>()
            .Initialize(Config, () => monsters.Select(m => m.Instance).FirstOrDefault(model => model != null));
        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded. {Settings.SingKey.Value} starts a song to practise.");
    }
}
