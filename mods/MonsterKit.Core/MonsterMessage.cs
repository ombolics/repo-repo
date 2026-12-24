using System;
using System.IO;

namespace MonsterKit.Core;

/// <summary>What the host tells the other players' copies of the monster.</summary>
public enum MessageKind : byte
{
    /// <summary>Where the monster is and what it is doing; sent several times a second. An unknown id means "create it".</summary>
    Snapshot = 1,

    /// <summary>A punch connects in front of the monster.</summary>
    Punch = 2,

    /// <summary>A barrel leaves the hand (from <see cref="MonsterMessage.Position"/> to <see cref="MonsterMessage.Target"/>).</summary>
    Barrel = 3,

    /// <summary>The barrel went off at <see cref="MonsterMessage.Position"/>.</summary>
    Explosion = 4,

    /// <summary>The monster was hurt (flash red).</summary>
    Hurt = 5,

    /// <summary>The monster is gone.</summary>
    Despawn = 6,
}

/// <summary>A point in the level without needing Unity's vector type.</summary>
public readonly struct Point3
{
    public Point3(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public float X { get; }

    public float Y { get; }

    public float Z { get; }

    internal bool IsFinite => IsFiniteNumber(X) && IsFiniteNumber(Y) && IsFiniteNumber(Z);

    internal static bool IsFiniteNumber(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}

/// <summary>
/// One network message and its byte format. Every kind uses the same fields (unused ones stay 0), which keeps the format trivial.
/// Bytes from the network are not trusted: <see cref="TryDecode"/> refuses anything malformed instead of throwing.
/// </summary>
public struct MonsterMessage
{
    // Part of the channel, so that players with different versions of the format ignore each other.
    private const string FormatVersion = "1";

    private const int Length = 4 + 1 + 4 + 12 + 12 + 4 + 1 + 1 + 4 + 4 + 4;

    public MessageKind Kind { get; set; }

    public int MonsterId { get; set; }

    public Point3 Position { get; set; }

    /// <summary>Barrel: where it is thrown.</summary>
    public Point3 Target { get; set; }

    /// <summary>Snapshot, punch: the direction the monster faces, degrees around the up axis.</summary>
    public float Yaw { get; set; }

    public MonsterState State { get; set; }

    public bool Moving { get; set; }

    /// <summary>Snapshot: speed in m/s. Barrel: flight time in seconds. Explosion: size.</summary>
    public float Amount { get; set; }

    /// <summary>Punch, explosion: damage.</summary>
    public int Damage { get; set; }

    /// <summary>Punch, explosion: knockback.</summary>
    public float Force { get; set; }

    /// <summary>
    /// Several monsters, also of different mods, share one Photon event code. This number at the start of a message says which
    /// monster it is about; it is the same on every machine because it only depends on the name.
    /// </summary>
    public static int ChannelOf(string monster)
    {
        unchecked
        {
            uint hash = 2166136261; // FNV-1a; string.GetHashCode differs from run to run
            foreach (char c in FormatVersion + "/" + monster)
            {
                hash = (hash ^ c) * 16777619;
            }

            return (int)hash;
        }
    }

    public byte[] Encode(int channel)
    {
        using var stream = new MemoryStream(Length);
        using var writer = new BinaryWriter(stream);
        writer.Write(channel);
        writer.Write((byte)Kind);
        writer.Write(MonsterId);
        Write(writer, Position);
        Write(writer, Target);
        writer.Write(Yaw);
        writer.Write((byte)State);
        writer.Write(Moving);
        writer.Write(Amount);
        writer.Write(Damage);
        writer.Write(Force);
        writer.Flush();
        return stream.ToArray();
    }

    public static bool TryDecode(byte[]? data, int channel, out MonsterMessage message)
    {
        message = default;
        if (data == null || data.Length != Length)
        {
            return false;
        }

        using var reader = new BinaryReader(new MemoryStream(data, writable: false));
        if (reader.ReadInt32() != channel)
        {
            return false;
        }

        var read = new MonsterMessage
        {
            Kind = (MessageKind)reader.ReadByte(),
            MonsterId = reader.ReadInt32(),
            Position = ReadPoint(reader),
            Target = ReadPoint(reader),
            Yaw = reader.ReadSingle(),
            State = (MonsterState)reader.ReadByte(),
            Moving = reader.ReadBoolean(),
            Amount = reader.ReadSingle(),
            Damage = reader.ReadInt32(),
            Force = reader.ReadSingle(),
        };

        bool valid = Enum.IsDefined(typeof(MessageKind), read.Kind)
            && Enum.IsDefined(typeof(MonsterState), read.State)
            && read.Position.IsFinite
            && read.Target.IsFinite
            && Point3.IsFiniteNumber(read.Yaw)
            && Point3.IsFiniteNumber(read.Amount) && read.Amount >= 0f && read.Amount <= 100f
            && Point3.IsFiniteNumber(read.Force) && read.Force >= 0f && read.Force <= 1000f
            && read.Damage >= 0 && read.Damage <= 1000;
        if (valid)
        {
            message = read;
        }

        return valid;
    }

    private static void Write(BinaryWriter writer, Point3 point)
    {
        writer.Write(point.X);
        writer.Write(point.Y);
        writer.Write(point.Z);
    }

    private static Point3 ReadPoint(BinaryReader reader) => new Point3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
}
