using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BetterUtilities.Decoy;

/// <summary>
/// Keyboard check through the game's Input System package. The legacy <c>UnityEngine.Input</c> class is not usable in this
/// game, so config keeps the familiar <see cref="KeyCode"/> names and we translate them.
/// </summary>
internal static class Hotkey
{
    private static readonly Dictionary<KeyCode, Key> _known = new();

    public static bool WentDown(KeyCode code) => Control(code)?.wasPressedThisFrame == true;

    public static bool IsHeld(KeyCode code) => Control(code)?.isPressed == true;

    public static bool CancelPressed => Mouse.current?.rightButton.wasPressedThisFrame == true;

    private static KeyControl? Control(KeyCode code)
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null || code == KeyCode.None)
        {
            return null;
        }

        if (!_known.TryGetValue(code, out Key key))
        {
            key = Translate(code);
            _known[code] = key;
        }

        return key == Key.None ? null : keyboard[key];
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

        Plugin.Log.LogWarning($"Key {code} has no Input System equivalent; it cannot be used.");
        return Key.None;
    }
}
