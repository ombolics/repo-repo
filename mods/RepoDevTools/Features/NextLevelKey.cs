using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RepoDevTools.Features;

/// <summary>
/// Completes the current level on a key press, so the shop can be tested without playing. Does what the game's own developer
/// command does; in the shop and the truck it goes on to the next stop, in the arena it ends the run.
/// </summary>
internal sealed class NextLevelKey : MonoBehaviour
{
    private bool _failed;

    private void Update()
    {
        Key key = Plugin.Settings.NextLevelKey.Value;
        if (_failed || !Plugin.Settings.Enabled.Value || key == Key.None || Keyboard.current?[key].wasPressedThisFrame != true)
        {
            return;
        }

        try
        {
            GoOn();
        }
        catch (Exception e)
        {
            _failed = true;
            Plugin.Log.LogError($"The next-level key is switched off: {e}");
        }
    }

    private static void GoOn()
    {
        if (!RunManager.instance || !LevelGenerator.Instance || !LevelGenerator.Instance.Generated
            || !SemiFunc.IsMasterClientOrSingleplayer())
        {
            return;
        }

        bool arena = SemiFunc.RunIsArena();
        if (arena || SemiFunc.RunIsLevel() || SemiFunc.RunIsShop() || SemiFunc.RunIsLobby())
        {
            Plugin.Log.LogInfo("Next level (key pressed).");
            RunManager.instance.ChangeLevel(true, arena); // ignored by the game while a change is already running
        }
    }
}
