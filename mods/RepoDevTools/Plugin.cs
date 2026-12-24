using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RepoDevTools.Config;
using RepoDevTools.Features;
using UnityEngine;

namespace RepoDevTools;

/// <summary>
/// Development-only plugin (never published): dumps the game's asset-side balance numbers at every level start and can
/// unlock the game's own debug console for local testing. Composition root only; features live in <c>Features/</c>.
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public sealed class Plugin : BaseUnityPlugin
{
    private Harmony? _harmony;

    internal static ManualLogSource Log { get; private set; } = null!;

    internal static ModConfig Settings { get; private set; } = null!;

    /// <summary>Runs coroutines for features that are not MonoBehaviours themselves (the dump waits a moment after generation).</summary>
    internal static Plugin Instance { get; private set; } = null!;

    private void Awake()
    {
        Log = Logger;
        Instance = this;

        // Keep the plugin object alive when the game swaps scenes (common safeguard in Unity BepInEx mods).
        gameObject.transform.parent = null;
        gameObject.hideFlags = HideFlags.HideAndDontSave;

        Settings = new ModConfig(Config);
        gameObject.AddComponent<DebugConsoleUnlock>();
        gameObject.AddComponent<NextLevelKey>();

        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll(typeof(Plugin).Assembly);

        Log.LogWarning($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded: DEVELOPMENT TOOL, not for normal play " +
                       $"(enabled: {Settings.Enabled.Value}, balance dump: {Settings.DumpOnLevelStart.Value}, " +
                       $"debug console: {Settings.UnlockDebugConsole.Value}).");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}
