using System.Reflection;
using HarmonyLib;

namespace MonsterKit;

/// <summary>
/// Game fields that are not public, read by reflection once so that a renamed field turns into one logged warning, not an
/// exception in the frame loop. Verified present in game 0.5.0.
/// </summary>
internal static class GameFields
{
    private static readonly FieldInfo? PlayerDead = AccessTools.Field(typeof(PlayerAvatar), "deadSet");
    private static readonly FieldInfo? PlayerDisabled = AccessTools.Field(typeof(PlayerAvatar), "isDisabled");
    private static readonly FieldInfo? ExtractionsDone = AccessTools.Field(typeof(RoundDirector), "allExtractionPointsCompleted");
    private static readonly FieldInfo? PlayerCrouching = AccessTools.Field(typeof(PlayerAvatar), "isCrouching");
    private static readonly FieldInfo? PlayerCrawling = AccessTools.Field(typeof(PlayerAvatar), "isCrawling");

    /// <summary>True once the player's death has been processed (they are a spectator then). False if the field is unreadable.</summary>
    public static bool IsPlayerDead(PlayerAvatar avatar)
    {
        return PlayerDead != null && PlayerDead.GetValue(avatar) is true;
    }

    /// <summary>The player is crouching (false if the field is unreadable).</summary>
    public static bool IsPlayerCrouching(PlayerAvatar avatar) => PlayerCrouching != null && PlayerCrouching.GetValue(avatar) is true;

    /// <summary>The player is crawling (false if the field is unreadable).</summary>
    public static bool IsPlayerCrawling(PlayerAvatar avatar) => PlayerCrawling != null && PlayerCrawling.GetValue(avatar) is true;

    /// <summary>The player is out of play for now, e.g. dead or still loading (false if the field is unreadable).</summary>
    public static bool IsPlayerDisabled(PlayerAvatar avatar) => PlayerDisabled != null && PlayerDisabled.GetValue(avatar) is true;

    /// <summary>Every extraction point of the level is done (false if the field is unreadable).</summary>
    public static bool IsLevelDone()
    {
        return RoundDirector.instance != null && ExtractionsDone != null && ExtractionsDone.GetValue(RoundDirector.instance) is true;
    }

    public static bool AllFound()
    {
        return PlayerDead != null && PlayerDisabled != null && ExtractionsDone != null
            && PlayerCrouching != null && PlayerCrawling != null;
    }
}
