using System.IO;

namespace BetterUtilities.Core.Decoy;

public enum DecoyMessageKind : byte
{
    /// <summary>From the thrower: a decoy leaves the hand at A with velocity B.</summary>
    Throw = 1,

    /// <summary>From the host: the decoy lies at A.</summary>
    Follow = 2,

    /// <summary>From the host: it wakes up at A.</summary>
    Wake = 3,

    /// <summary>From the host: it is over at A, see <see cref="DecoyMessage.End"/>.</summary>
    Gone = 4,
}

/// <summary>
/// One network message and its byte format. Bytes from the network are not trusted: <see cref="TryDecode"/> refuses anything
/// malformed instead of throwing.
/// </summary>
public readonly struct DecoyMessage
{
    // First byte of every message, so that players with different versions of the format ignore each other.
    public const byte FormatVersion = 1;

    private const int Length = 1 + 1 + 4 + 4 + 12 + 12 + 1;

    public DecoyMessage(DecoyMessageKind kind, int actor, int number, Point3 a, Point3 b = default, DecoyEnd end = DecoyEnd.None)
    {
        Kind = kind;
        Actor = actor;
        Number = number;
        A = a;
        B = b;
        End = end;
    }

    public DecoyMessageKind Kind { get; }

    /// <summary>Who threw it. Together with <see cref="Number"/> this names the decoy.</summary>
    public int Actor { get; }

    /// <summary>The thrower's running number.</summary>
    public int Number { get; }

    public Point3 A { get; }

    public Point3 B { get; }

    public DecoyEnd End { get; }

    public byte[] Encode()
    {
        using var stream = new MemoryStream(Length);
        using var writer = new BinaryWriter(stream);
        writer.Write(FormatVersion);
        writer.Write((byte)Kind);
        writer.Write(Actor);
        writer.Write(Number);
        Write(writer, A);
        Write(writer, B);
        writer.Write((byte)End);
        writer.Flush();
        return stream.ToArray();
    }

    public static bool TryDecode(byte[]? data, out DecoyMessage message)
    {
        message = default;
        if (data == null || data.Length != Length || data[0] != FormatVersion)
        {
            return false;
        }

        using var reader = new BinaryReader(new MemoryStream(data));
        reader.ReadByte();
        var kind = (DecoyMessageKind)reader.ReadByte();
        int actor = reader.ReadInt32();
        int number = reader.ReadInt32();
        Point3 a = Read(reader);
        Point3 b = Read(reader);
        var end = (DecoyEnd)reader.ReadByte();
        if (kind < DecoyMessageKind.Throw || kind > DecoyMessageKind.Gone || end > DecoyEnd.Lost || !a.IsFinite || !b.IsFinite)
        {
            return false;
        }

        message = new DecoyMessage(kind, actor, number, a, b, end);
        return true;
    }

    private static void Write(BinaryWriter writer, Point3 point)
    {
        writer.Write(point.X);
        writer.Write(point.Y);
        writer.Write(point.Z);
    }

    private static Point3 Read(BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
}
