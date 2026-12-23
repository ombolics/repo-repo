using MonsterKit.Core;

namespace MonsterKit;

/// <summary>
/// What a monster wants from the player it caught, supplied by the mod. Used only where the monster thinks (singleplayer or
/// the host). There is one per definition, so only one of its monsters can demand something at a time.
/// </summary>
internal interface IMonsterDemand
{
    /// <summary>Read every frame between <see cref="Begin"/> and <see cref="End"/>.</summary>
    DemandVerdict Verdict { get; }

    /// <summary>The monster stands in front of <paramref name="player"/> and starts waiting. The verdict starts as pending.</summary>
    void Begin(PlayerAvatar player);

    /// <summary>The monster stopped waiting, because of the verdict or something else (the player ran or died, it was hit).</summary>
    /// <param name="attacks">It attacks the player now.</param>
    void End(bool attacks);
}
