using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace DeathReplay.Playback;

/// <summary>Borrows the game's own look at runtime: the HUD font, the menu colours and sounds, and the truck's monitor.</summary>
internal static class GameLook
{
    // The colours of the game's menus (MenuButton, MenuSelectionBox, AssetManager.colorYellow).
    public static readonly Color Idle = Color.gray;
    public static readonly Color Hover = Color.white;
    public static readonly Color Yellow = new(1f, 0.55f, 0f);
    public static readonly Color SelectionIdle = new(0.08f, 0.2f, 0.4f, 0.75f);
    public static readonly Color SelectionMoving = new(0.2f, 0.5f, 1f, 1f);

    private static readonly MethodInfo? _keyNames = AccessTools.Method(typeof(SemiFunc), "InputDisplayReplaceTags");
    private static readonly MethodInfo? _hoverSound = AccessTools.Method(typeof(MenuManager), "MenuEffectHover");
    private static readonly MethodInfo? _clickSound = AccessTools.Method(typeof(MenuManager), "MenuEffectClick");

    /// <summary>The name of the player's interact key as the game writes it.</summary>
    public static string InteractKey()
    {
        try
        {
            return Call(_keyNames, null, "[interact]") as string ?? "E";
        }
        catch (Exception)
        {
            return "E";
        }
    }

    public static void ApplyFont(TextMeshProUGUI text)
    {
        TextMeshProUGUI? hud = HudText();
        if (hud)
        {
            text.font = hud!.font;
        }
    }

    /// <summary>A glowing copy of the HUD's letters, or null if the HUD is not there.</summary>
    public static Material? GlowingLetters()
    {
        TextMeshProUGUI? hud = HudText();
        Material? material = hud ? hud!.fontSharedMaterial : null;
        return material && !material!.shader.name.Contains("Overlay") ? new Material(material) : null;
    }

    public static void PlayHover() => Play(_hoverSound);

    // The game's click effect would also flash the selection box of its own menu: "sound only" leaves that out.
    public static void PlayClick() => Play(_clickSound, MenuManager.MenuClickEffectType.Confirm);

    /// <summary>The monitor that hangs in every truck, or null.</summary>
    public static MeshFilter? TruckMonitor()
    {
        return Resources.FindObjectsOfTypeAll<MeshFilter>()
            .FirstOrDefault(f => f.gameObject.scene.IsValid() && f.sharedMesh && f.sharedMesh.name == "Truck Screen" && f.GetComponent<Renderer>());
    }

    private static TextMeshProUGUI? HudText()
    {
        return MissionUI.instance ? MissionUI.instance.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void Play(MethodInfo? sound, params object[] arguments)
    {
        if (MenuManager.instance)
        {
            Call(sound, MenuManager.instance, arguments);
        }
    }

    // Game updates add optional parameters to these methods; filling them in here works with every version.
    private static object? Call(MethodInfo? method, object? target, params object[] given)
    {
        if (method == null)
        {
            return null;
        }

        var arguments = new List<object?>(given);
        foreach (ParameterInfo parameter in method.GetParameters().Skip(given.Length))
        {
            arguments.Add(parameter.Name == "soundOnly" ? true : parameter.HasDefaultValue ? parameter.DefaultValue : null);
        }

        return method.Invoke(target, arguments.ToArray());
    }
}
