using System.Collections.Generic;

namespace DeathReplay.Recording;

/// <summary>A finished recording of one death, kept in memory only.</summary>
internal sealed class Clip
{
    public Clip(string player, double[] times, IReadOnlyList<Picture> pictures, float[] sound, int sampleRate, double length)
    {
        Player = player;
        Times = times;
        Pictures = pictures;
        Sound = sound;
        SampleRate = sampleRate;
        Length = length;
    }

    public string Player { get; }

    /// <summary>When each picture is due, in seconds from the start of the clip.</summary>
    public double[] Times { get; }

    public IReadOnlyList<Picture> Pictures { get; }

    public float[] Sound { get; }

    public int SampleRate { get; }

    public double Length { get; }
}
