using System;

namespace DeathReplay.Core;

/// <summary>Makes a dark picture readable: lifts the shadows a lot and bright parts only a little.</summary>
public static class BrightnessCurve
{
    /// <summary>New value for each of the 256 levels of a colour channel. 1 changes nothing, more is brighter.</summary>
    public static byte[] Create(float brightness)
    {
        double exponent = brightness > 0f ? 1.0 / brightness : 1.0;
        var table = new byte[256];
        for (int i = 0; i < table.Length; i++)
        {
            table[i] = (byte)Math.Round(255 * Math.Pow(i / 255.0, exponent));
        }

        return table;
    }

    /// <summary>Applies the table to the first <paramref name="length"/> bytes of an RGBA picture, leaving alpha alone.</summary>
    public static void Apply(byte[] table, byte[] rgba, int length)
    {
        for (int i = 0; i + 3 < length; i += 4)
        {
            rgba[i] = table[rgba[i]];
            rgba[i + 1] = table[rgba[i + 1]];
            rgba[i + 2] = table[rgba[i + 2]];
        }
    }
}
