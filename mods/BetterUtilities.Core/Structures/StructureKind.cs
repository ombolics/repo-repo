namespace BetterUtilities.Core.Structures;

public enum StructureKind : byte
{
    /// <summary>A plank deck from the player's feet to a spot in front, level or as a ramp.</summary>
    Bridge = 0,

    /// <summary>A platform that jumps up under the player.</summary>
    Tower = 1,
}
