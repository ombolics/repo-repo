using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Events.Geyser;

/// <summary>
/// Keyboard check through the game's Input System package. The legacy <c>UnityEngine.Input</c> class is not usable in this
/// game, so config keeps the familiar <see cref="KeyCode"/> names and we translate them.
/// </summary>
internal static class Hotkey
{
    private static KeyCode _cachedCode = KeyCode.None;
    private static Key _cachedKey = Key.None;

    public static bool WasPressedThisFrame(KeyCode code)
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null || code == KeyCode.None)
        {
            return false;
        }

        if (code != _cachedCode)
        {
            _cachedKey = Translate(code);
            _cachedCode = code;
        }

        return _cachedKey != Key.None && keyboard[_cachedKey].wasPressedThisFrame;
    }

    // KeyCode and Key share most names (F9, A, Space); the digit rows are the main difference.
    private static Key Translate(KeyCode code)
    {
        string name = code.ToString();
        if (name.StartsWith("Alpha", StringComparison.Ordinal))
        {
            name = "Digit" + name.Substring("Alpha".Length);
        }
        else if (name.StartsWith("Keypad", StringComparison.Ordinal))
        {
            name = "Numpad" + name.Substring("Keypad".Length);
        }

        if (Enum.TryParse(name, out Key key))
        {
            return key;
        }

        Plugin.Log.LogWarning($"Key {code} has no Input System equivalent; the geyser key is disabled.");
        return Key.None;
    }
}
