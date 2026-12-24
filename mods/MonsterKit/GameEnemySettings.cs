namespace MonsterKit;

/// <summary>
/// Makes a monster one of the game's own enemies (see <see cref="GameEnemyKind"/>): it has a physical body that can be hit,
/// grabbed and thrown, and the game's director may pick it for a level. The numbers describe the model, not a preference, so
/// they are not settings.
/// </summary>
internal sealed class GameEnemySettings
{
    /// <summary>Radius of the body in metres. It has to fit through the game's doors.</summary>
    public float Radius { get; set; } = 0.35f;

    /// <summary>Height of the body in metres, from the feet up.</summary>
    public float Height { get; set; } = 2f;

    /// <summary>
    /// Clip while it is stunned or carried, played over and over. The body itself is limp then and falls over by physics, so a
    /// clip that falls over by itself does not fit. Empty = as for the other monsters.
    /// </summary>
    public string StunClip { get; set; } = string.Empty;
}
