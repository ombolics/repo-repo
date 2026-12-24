namespace MonsterKit.Core;

/// <summary>Whether the target did what the monster wants from it.</summary>
public enum DemandVerdict
{
    /// <summary>Not decided yet: the monster keeps waiting.</summary>
    Pending,

    /// <summary>The monster is content and leaves everybody alone for a while.</summary>
    Met,

    /// <summary>The monster attacks.</summary>
    Refused,
}
