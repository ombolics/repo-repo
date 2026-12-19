using System;
using HarmonyLib;
using RepoDevTools.Features;

namespace RepoDevTools.Patches;

/// <summary>
/// <c>GameDirector.SetStart</c> runs once per level on every client, right after level generation is done
/// (<c>LevelGenerator.GenerateDoneApply</c>): all directors are set up and the level's enemies and valuables exist.
/// </summary>
[HarmonyPatch(typeof(GameDirector), nameof(GameDirector.SetStart))]
internal static class GameDirectorPatch
{
    private static bool _errorLogged;

    [HarmonyPostfix]
    private static void Postfix()
    {
        if (!Plugin.Settings.Enabled.Value || !Plugin.Settings.DumpOnLevelStart.Value)
        {
            return;
        }

        try
        {
            BalanceDumper.ScheduleDump();
        }
        catch (Exception e)
        {
            if (!_errorLogged)
            {
                _errorLogged = true;
                Plugin.Log.LogError($"Could not schedule the balance dump (logged once): {e}");
            }
        }
    }
}
