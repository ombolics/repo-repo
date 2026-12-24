using System;
using System.Collections.Generic;
using System.IO;

namespace CustomEnemies.Core.Singing;

/// <summary>State of the singer's microphone.</summary>
public enum MicrophoneState : byte
{
    Working,
    Muted,

    /// <summary>There is none, so the player cannot sing and must not be punished for it.</summary>
    Missing,
}

/// <summary>Why a song on stage is over.</summary>
public enum StageEnd : byte
{
    Attack,
    Spared,

    /// <summary>Nobody won: the singer died or left, or the monster was hit.</summary>
    Cancelled,
}

/// <summary>What the players of a room tell each other about a song. Bytes from the network are checked, not trusted.</summary>
public abstract record StageMessage(int Session)
{
    // Changes with the format, so that different versions of the mod ignore each other.
    private const int Magic = 0x31474E53;
    private const int MaxFrames = 200;
    private const int MaxSongId = 64;

    public byte[] Encode()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Magic);
        writer.Write(Session);
        switch (this)
        {
            case StageStart start:
                writer.Write((byte)1);
                writer.Write(start.Singer);
                writer.Write(start.SongId);
                writer.Write(start.Tempo);
                writer.Write(start.Threshold);
                writer.Write(start.Patience);
                break;
            case VoiceBatch batch:
                writer.Write((byte)2);
                writer.Write(batch.Time);
                writer.Write((byte)batch.Microphone);
                int count = Math.Min(batch.Frames.Count, MaxFrames);
                writer.Write((byte)count);
                for (int i = 0; i < count; i++)
                {
                    writer.Write((float)batch.Frames[i].Time);
                    writer.Write((float)batch.Frames[i].Midi);
                    writer.Write((float)batch.Frames[i].Level);
                }

                break;
            case StageOver over:
                writer.Write((byte)3);
                writer.Write((byte)over.Reason);
                break;
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Returns null for anything that is not a well-formed message of this version.</summary>
    public static StageMessage? Decode(byte[]? data)
    {
        if (data == null || data.Length < 9 || data.Length > 4096)
        {
            return null;
        }

        try
        {
            using var reader = new BinaryReader(new MemoryStream(data, writable: false));
            if (reader.ReadInt32() != Magic)
            {
                return null;
            }

            int session = reader.ReadInt32();
            StageMessage? message = reader.ReadByte() switch
            {
                1 => ReadStart(reader, session),
                2 => ReadBatch(reader, session),
                3 => reader.ReadByte() is var reason && reason <= (byte)StageEnd.Cancelled ? new StageOver(session, (StageEnd)reason) : null,
                _ => null,
            };
            return reader.BaseStream.Position == data.Length ? message : null;
        }
        catch (Exception e) when (e is IOException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    private static StageStart? ReadStart(BinaryReader reader, int session)
    {
        var start = new StageStart(
            session, reader.ReadInt32(), reader.ReadString(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        bool valid = start.SongId.Length <= MaxSongId
            && start.Tempo is >= 0.4f and <= 1.5f && start.Threshold is >= 0f and <= 1f && start.Patience is >= 0f and <= 30f;
        return valid ? start : null;
    }

    private static VoiceBatch? ReadBatch(BinaryReader reader, int session)
    {
        float time = reader.ReadSingle();
        byte microphone = reader.ReadByte();
        int count = reader.ReadByte();
        bool valid = IsSane(time) && microphone <= (byte)MicrophoneState.Missing && count <= MaxFrames;
        var frames = new PitchFrame[count];
        for (int i = 0; i < count; i++)
        {
            float at = reader.ReadSingle();
            float midi = reader.ReadSingle();
            float level = reader.ReadSingle();

            // NaN is a valid pitch: it means that nothing with a pitch was heard.
            valid &= IsSane(at) && (float.IsNaN(midi) || IsSane(midi)) && IsSane(level);
            frames[i] = new PitchFrame(at, midi, level);
        }

        return valid ? new VoiceBatch(session, time, (MicrophoneState)microphone, frames) : null;
    }

    private static bool IsSane(float value) => value is >= -1000f and <= 1000f;
}

/// <summary>Host to everyone: this player has to sing this song now. Carries the host's rules, so that all machines judge alike.</summary>
public sealed record StageStart(int Session, int Singer, string SongId, float Tempo, float Threshold, float Patience) : StageMessage(Session);

/// <summary>Singer to everyone, several times a second: the pitches heard since the last batch. No sound is sent.</summary>
public sealed record VoiceBatch(int Session, float Time, MicrophoneState Microphone, IReadOnlyList<PitchFrame> Frames) : StageMessage(Session)
{
    /// <summary>
    /// Rounds to what fits the message. The singer's own machine has to judge the rounded values too, or its result could
    /// differ from the others'.
    /// </summary>
    public static VoiceBatch Of(int session, double time, MicrophoneState microphone, IReadOnlyList<PitchFrame> heard)
    {
        var frames = new PitchFrame[heard.Count];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = new PitchFrame((float)heard[i].Time, (float)heard[i].Midi, (float)heard[i].Level);
        }

        return new VoiceBatch(session, (float)time, microphone, frames);
    }
}

/// <summary>Host to everyone: the song is over.</summary>
public sealed record StageOver(int Session, StageEnd Reason) : StageMessage(Session);
