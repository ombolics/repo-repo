using System.Diagnostics;

namespace DeathReplay.Recording;

/// <summary>One clock for pictures and sound. Unity's own time cannot be read on the audio thread.</summary>
internal static class Clock
{
    private static readonly Stopwatch _watch = Stopwatch.StartNew();

    public static double Now => _watch.Elapsed.TotalSeconds;
}
