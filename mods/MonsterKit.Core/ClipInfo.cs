namespace MonsterKit.Core;

/// <summary>Name and length of one animation clip available on the model.</summary>
public readonly struct ClipInfo
{
    public ClipInfo(string name, float length)
    {
        Name = name ?? string.Empty;
        Length = length;
    }

    public string Name { get; }

    /// <summary>Length in seconds; 0 for additive pose clips, which are not meant to be played on their own.</summary>
    public float Length { get; }
}

/// <summary>A clip picked for a state.</summary>
public sealed class ClipChoice
{
    public ClipChoice(string name, float length, bool loop)
    {
        Name = name;
        Length = length;
        Loop = loop;
    }

    public string Name { get; }

    public float Length { get; }

    /// <summary>True for idle and movement, false for attack and death (play once).</summary>
    public bool Loop { get; }
}
