using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterKit;

/// <summary>
/// Keyboard check through the game's Input System package (the legacy <c>UnityEngine.Input</c> class is not usable in this
/// game). Config keeps the familiar <see cref="KeyCode"/> names and we translate them.
/// </summary>
internal static class Hotkey
{
    public static bool WasPressedThisFrame(KeyCode code)
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null || code == KeyCode.None)
        {
            return false;
        }

        string name = code.ToString();
        if (name.StartsWith("Alpha", StringComparison.Ordinal))
        {
            name = "Digit" + name.Substring("Alpha".Length);
        }
        else if (name.StartsWith("Keypad", StringComparison.Ordinal))
        {
            name = "Numpad" + name.Substring("Keypad".Length);
        }

        return Enum.TryParse(name, out Key key) && key != Key.None && keyboard[key].wasPressedThisFrame;
    }
}
