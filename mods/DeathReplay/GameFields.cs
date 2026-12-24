using System.Reflection;
using HarmonyLib;
using Photon.Voice;
using UnityEngine;

namespace DeathReplay;

/// <summary>
/// Game fields that are not public in the installed game (the GameLibs reference publicizes them, so using them directly would
/// compile in CI and fail in the game). Only <c>deadSet</c> is essential.
/// </summary>
internal static class GameFields
{
    private static readonly FieldInfo? DeadSet = AccessTools.Field(typeof(PlayerAvatar), "deadSet");
    private static readonly FieldInfo? PlayerName = AccessTools.Field(typeof(PlayerAvatar), "playerName");
    private static readonly FieldInfo? DeathHead = AccessTools.Field(typeof(PlayerAvatar), "playerDeathHead");
    private static readonly FieldInfo? RightArm = AccessTools.Field(typeof(PlayerAvatarVisuals), "playerAvatarRightArm");
    private static readonly FieldInfo? VoiceStream = AccessTools.Field(typeof(PlayerVoiceChat), "localVoice");
    private static readonly FieldInfo? MicDevice = AccessTools.Field(typeof(SessionManager), "micDeviceCurrent");

    public static bool CanSeeDeaths => DeadSet != null;

    public static bool IsDead(PlayerAvatar player) => DeadSet!.GetValue(player) is true;

    public static string NameOf(PlayerAvatar player)
    {
        return PlayerName?.GetValue(player) is string { Length: > 0 } name ? name : "Semibot";
    }

    public static Component? HeadOf(PlayerAvatar player) => DeathHead?.GetValue(player) as Component;

    public static Transform? ClawOf(PlayerAvatarVisuals visuals)
    {
        var arm = RightArm?.GetValue(visuals) as PlayerAvatarRightArm;
        return arm ? arm!.grabberClawParent : null;
    }

    public static LocalVoice? LocalVoice()
    {
        PlayerVoiceChat? chat = PlayerVoiceChat.instance;
        return chat ? VoiceStream?.GetValue(chat) as LocalVoice : null;
    }

    /// <summary>The microphone from the game's settings: empty is the default device, null means switched off.</summary>
    public static string? Microphone()
    {
        return SessionManager.instance && MicDevice != null ? MicDevice.GetValue(SessionManager.instance) as string : string.Empty;
    }
}
