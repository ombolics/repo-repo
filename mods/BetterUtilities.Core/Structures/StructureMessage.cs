using System.IO;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Structures;

public enum StructureMessageKind : byte
{
    /// <summary>From a player to the host: may I build this?</summary>
    Request = 1,

    /// <summary>From the host: it stands, for <see cref="StructureMessage.Seconds"/>.</summary>
    Built = 2,

    /// <summary>From the host: it falls now.</summary>
    Collapse = 3,

    /// <summary>From the host: the request was turned down.</summary>
    Refused = 4,
}

/// <summary>
/// One network message and its byte format. Bytes from the network are not trusted: <see cref="TryDecode"/> refuses anything
/// malformed instead of throwing.
/// </summary>
public readonly struct StructureMessage
{
    // First byte of every message, so that players with different versions of the format ignore each other.
    public const byte FormatVersion = 1;

    /// <summary>Longest time a structure may stand; also the upper limit of the setting.</summary>
    public const float MaxSeconds = 120f;

    private const int Length = 1 + 1 + 4 + 4 + 1 + 12 + 4 + 4 + 4 + 4;

    public StructureMessage(StructureMessageKind kind, int actor, int number, StructurePose pose, float seconds = 0f)
    {
        Kind = kind;
        Actor = actor;
        Number = number;
        Pose = pose;
        Seconds = seconds;
    }

    public StructureMessageKind Kind { get; }

    /// <summary>Who builds. Together with <see cref="Number"/> this names the structure.</summary>
    public int Actor { get; }

    /// <summary>The builder's running number.</summary>
    public int Number { get; }

    public StructurePose Pose { get; }

    public float Seconds { get; }

    public byte[] Encode()
    {
        using var stream = new MemoryStream(Length);
        using var writer = new BinaryWriter(stream);
        writer.Write(FormatVersion);
        writer.Write((byte)Kind);
        writer.Write(Actor);
        writer.Write(Number);
        writer.Write((byte)Pose.Kind);
        writer.Write(Pose.Position.X);
        writer.Write(Pose.Position.Y);
        writer.Write(Pose.Position.Z);
        writer.Write(Pose.Yaw);
        writer.Write(Pose.Slope);
        writer.Write(Pose.Height);
        writer.Write(Seconds);
        writer.Flush();
        return stream.ToArray();
    }

    public static bool TryDecode(byte[]? data, out StructureMessage message)
    {
        message = default;
        if (data == null || data.Length != Length || data[0] != FormatVersion)
        {
            return false;
        }

        using var reader = new BinaryReader(new MemoryStream(data));
        reader.ReadByte();
        var kind = (StructureMessageKind)reader.ReadByte();
        int actor = reader.ReadInt32();
        int number = reader.ReadInt32();
        var structure = (StructureKind)reader.ReadByte();
        var position = new Point3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        var pose = new StructurePose(structure, position, reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        float seconds = reader.ReadSingle();
        if (kind < StructureMessageKind.Request || kind > StructureMessageKind.Refused || !pose.IsSane
            || !(seconds >= 0f && seconds <= MaxSeconds))
        {
            return false;
        }

        message = new StructureMessage(kind, actor, number, pose, seconds);
        return true;
    }
}
