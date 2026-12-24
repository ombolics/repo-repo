using System;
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
    private static KeyCode _cachedCode = KeyCode.None;
    private static Key _cachedKey = Key.None;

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

        if (code != _cachedCode)
        {
            _cachedKey = Translate(code);
            _cachedCode = code;
        }

        return _cachedKey == Key.None ? null : keyboard[_cachedKey];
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

        Plugin.Log.LogWarning($"Key {code} has no Input System equivalent; the decoy cannot be thrown with it.");
        return Key.None;
    }
}
