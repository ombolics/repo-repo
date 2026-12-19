using BepInEx;
using BepInEx.Logging;
using Events.Config;
using Events.Geyser;
using UnityEngine;

namespace Events;

/// <summary>
/// Composition root. Events are small host-driven runners (see <c>Geyser/</c>); decisions live in <c>Events.Core</c>.
/// No Harmony patches yet: the geyser polls the game's own singletons instead of hooking into them.
/// </summary>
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

        string missing = GameFields.Missing();
        if (missing.Length > 0)
        {
            // A game update renamed something we rely on: stay inert instead of throwing in the game loop.
            Log.LogError($"Events is disabled: this game version lacks {missing}.");
            return;
        }

        gameObject.AddComponent<GeyserRunner>();

        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded (enabled: {Settings.Enabled.Value}).");
    }
}
