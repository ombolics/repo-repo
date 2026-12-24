using BepInEx;
using BepInEx.Logging;
using VoiceSwap.Core;
using VoiceSwap.Config;
using HarmonyLib;
using UnityEngine;

namespace VoiceSwap;

/// <summary>
/// Composition root of the mod. Keep this class boring: wire things together, nothing else.
/// Game behaviour lives in <c>Patches/</c>, decisions live in <c>VoiceSwap.Core</c>.
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public sealed class Plugin : BaseUnityPlugin
{
    private Harmony? _harmony;

    internal static ManualLogSource Log { get; private set; } = null!;

    internal static ModConfig Settings { get; private set; } = null!;

    private void Awake()
    {
        Log = Logger;

        // Keep the plugin object alive when the game swaps scenes (common safeguard in Unity BepInEx mods).
        gameObject.transform.parent = null;
        gameObject.hideFlags = HideFlags.HideAndDontSave;

        Settings = new ModConfig(Config);

        if (ModRules.IsActive(Settings.Enabled.Value))
        {
            StartCoroutine(Voices.VoicePacks.LoadAll(Settings.PacksFolder.Value, Paths.PluginPath, Settings.DisabledPackSet()));
        }

        gameObject.AddComponent<Testing.SpawnMenuRunner>();

        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll(typeof(Plugin).Assembly);

        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded " +
                    $"(enabled: {ModRules.IsActive(Settings.Enabled.Value)}).");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}
