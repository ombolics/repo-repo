using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VoiceSwap.Core;
using VoiceSwap.Voices;

namespace VoiceSwap.Testing;

/// <summary>Test aid: a key opens a list of the monsters with replaced voices, the digit keys spawn them. Host or singleplayer.</summary>
internal sealed class SpawnMenuRunner : MonoBehaviour
{
    private readonly SpawnMenu _menu = new();
    private Dictionary<string, EnemySetup> _monsters = new();
    private string _status = string.Empty;
    private GUIStyle? _style;
    private bool _failed;

    private void Update()
    {
        if (_failed)
        {
            return;
        }

        try
        {
            Tick();
        }
        catch (Exception e)
        {
            _failed = true;
            _menu.Close();
            Plugin.Log.LogError($"The spawn menu is off for this session: {e}");
        }
    }

    private void Tick()
    {
        Keyboard? keyboard = Keyboard.current;
        Key key = Plugin.Settings.SpawnMenuKey.Value;
        if (keyboard == null || key == Key.None || !Plugin.Settings.Enabled.Value)
        {
            _menu.Close();
            return;
        }

        if (!CanSpawn())
        {
            _menu.Close();
            if (keyboard[key].wasPressedThisFrame)
            {
                Plugin.Log.LogInfo("The spawn menu only works in a level, for the host or in singleplayer, once the voices are loaded.");
            }

            return;
        }

        if (!SemiFunc.NoTextInputsActive())
        {
            return;
        }

        if (keyboard[key].wasPressedThisFrame)
        {
            Toggle();
        }

        for (int digit = 1; digit <= SpawnMenu.MaxEntries && _menu.IsOpen; digit++)
        {
            if (keyboard[Key.Digit1 + (digit - 1)].wasPressedThisFrame && _menu.Pick(digit) is { } name)
            {
                _status = VoicedMonsters.Spawn(_monsters[name])
                    ? $"{name} is coming in a few seconds"
                    : "No room for a monster here, go further into the level";
                Plugin.Log.LogInfo($"Spawn menu: {_status}.");
            }
        }
    }

    private void Toggle()
    {
        _status = string.Empty;
        if (_menu.IsOpen)
        {
            _menu.Close();
            return;
        }

        _monsters = VoicedMonsters.Find();
        _menu.Open(_monsters.Keys);
    }

    private static bool CanSpawn() =>
        VoicePacks.Ready && LevelGenerator.Instance != null && LevelGenerator.Instance.Generated && EnemyDirector.instance != null
        && PlayerAvatar.instance != null && SemiFunc.RunIsLevel() && SemiFunc.IsMasterClientOrSingleplayer();

    private void OnGUI()
    {
        if (!_menu.IsOpen)
        {
            return;
        }

        _style ??= new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.UpperLeft, padding = new RectOffset(14, 14, 10, 10) };
        var text = new GUIContent($"{_menu.Text(Plugin.Settings.SpawnMenuKey.Value.ToString())}\n{_status}");
        Vector2 size = _style.CalcSize(text);
        GUI.Box(new Rect(20f, Screen.height * 0.25f, size.x, size.y), text, _style);
    }
}
