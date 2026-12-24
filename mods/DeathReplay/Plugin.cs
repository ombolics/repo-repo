using BepInEx;
using BepInEx.Logging;
using DeathReplay.Config;
using UnityEngine;

namespace DeathReplay;

/// <summary>
/// Composition root. Decisions live in <c>DeathReplay.Core</c>; <see cref="ReplayRunner"/> polls the game's own objects,
/// so there are no Harmony patches.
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

        if (!GameFields.CanSeeDeaths)
        {
            // A game update renamed what we rely on: stay inert instead of throwing in the game loop.
            Log.LogError("DeathReplay is disabled: this game version lacks PlayerAvatar.deadSet.");
            return;
        }

        gameObject.AddComponent<ReplayRunner>();
        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded (enabled: {Settings.Enabled.Value}).");
    }
}
