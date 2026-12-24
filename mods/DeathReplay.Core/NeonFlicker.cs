using System;

namespace DeathReplay.Core;

/// <summary>How bright an old neon sign is at a moment: mostly steady, with short stutters now and then.</summary>
public static class NeonFlicker
{
    private const double StutterEvery = 4.0;
    private const double StutterSeconds = 0.55;
    private const double BlinkSeconds = 0.07;

    /// <summary>Brightness from 0 to 1. Different seeds stutter at different moments.</summary>
    public static float Brightness(double time, int seed)
    {
        double hum = 0.95 + (0.05 * Math.Sin(time * 47));
        long round = (long)Math.Floor(time / StutterEvery);
        double begin = Noise(round, seed) * (StutterEvery - StutterSeconds);
        double into = time - (round * StutterEvery) - begin;
        if (into < 0 || into > StutterSeconds)
        {
            return (float)hum;
        }

        bool dark = Noise((long)(into / BlinkSeconds) + (round * 100), seed + 1) < 0.5;
        return dark ? 0.12f : (float)hum;
    }

    /// <summary>Whether the loose letter is lit: on for some seconds, then off for some.</summary>
    public static bool LooseLetterLit(double time)
    {
        double at = time % 7.0;
        return at < 4.2 || (at > 4.35 && at < 4.5);
    }

    /// <summary>Which of the arrows is lit, running from the first to the last and pausing once.</summary>
    public static int LitArrow(double time, int arrows) => arrows <= 0 ? -1 : (int)(time * 4 % (arrows + 1));

    private static double Noise(long n, int seed)
    {
        double x = Math.Sin((n * 127.1) + (seed * 311.7)) * 43758.5453;
        return x - Math.Floor(x);
    }
}
