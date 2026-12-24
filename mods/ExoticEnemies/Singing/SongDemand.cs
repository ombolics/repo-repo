using MonsterKit;
using MonsterKit.Core;
using ExoticEnemies.Core.Singing;

namespace ExoticEnemies.Singing;

/// <summary>What the caroler wants: a song from the player it stands in front of. Runs where the monster thinks (host).</summary>
internal sealed class SongDemand : IMonsterDemand
{
    private readonly SongStage _stage;

    public SongDemand(SongStage stage)
    {
        _stage = stage;
    }

    public DemandVerdict Verdict => _stage.HostOutcome switch
    {
        StageEnd.Attack => DemandVerdict.Refused,
        StageEnd.Spared => DemandVerdict.Met,

        // No song could be started: better a bored monster than an unfair one.
        StageEnd.Cancelled => DemandVerdict.Met,
        _ => DemandVerdict.Pending,
    };

    public void Begin(PlayerAvatar player) => _stage.HostBegin(player);

    public void End(bool attacks) => _stage.HostEnd(attacks);
}
