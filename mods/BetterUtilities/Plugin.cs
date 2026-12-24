using BepInEx;
using BepInEx.Logging;
using BetterUtilities.Config;
using BetterUtilities.Decoy;
using BetterUtilities.Structures;
using UnityEngine;

namespace BetterUtilities;

/// <summary>
/// Composition root. Every utility has its own folder here and in <c>BetterUtilities.Core</c>, and is started on its own: one that
/// does not work with this game version is left out and the others go on.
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
        StartUtilities();
        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded (enabled: {Settings.Enabled.Value}).");
    }

    private void StartUtilities()
    {
        string missing = GameFields.Missing();
        if (missing.Length > 0)
        {
            // A game update renamed something we rely on: stay inert instead of throwing in the game loop.
            Log.LogError($"The decoy and the structures are disabled: this game version lacks {missing}.");
            return;
        }

        gameObject.AddComponent<DecoyRunner>();
        gameObject.AddComponent<StructureRunner>();
    }
}
