using System;
using System.Collections.Generic;

namespace CustomEnemies.Core.Singing;

/// <summary>How well a stretch of singing fits the tune. All parts run from 0 to 1.</summary>
/// <param name="Score">The combined result.</param>
/// <param name="Coverage">How much of the time that should be sung had a clear pitch.</param>
/// <param name="Accuracy">How close the sung notes were, in the singer's own key.</param>
/// <param name="Contour">How well the ups and downs follow the tune. A monotone voice gets 0.</param>
/// <param name="KeyOffset">Semitones between the singer's key and the written one.</param>
/// <param name="Lag">Seconds the singer was behind the karaoke clock.</param>
public readonly record struct SongScore(
    double Score, double Coverage, double Accuracy, double Contour, double KeyOffset, double Lag);

/// <summary>
/// Compares pitch frames with a melody. Any key is fine, and so is being a little early or late; what counts is singing at the
/// right time and moving up and down like the tune does.
/// </summary>
public sealed class SongScorer
{
    private const double PerfectError = 1.0;
    private const double WorstError = 2.5;

    /// <summary>
    /// Consonants and breaths have no pitch, so this much coverage already counts as full. Real singers in the game reached
    /// only 0.3 to 0.5 with otherwise good notes.
    /// </summary>
    private const double FullCoverage = 0.5;
    private const double MinLag = -0.3;
    private const double MaxLag = 0.6;

    // NaN where the tune has a rest.
    private readonly double[] _reference;

    /// <param name="melody">The tune.</param>
    /// <param name="tempo">Speed multiplier: 1 is the written tempo.</param>
    public SongScorer(Melody melody, double tempo = 1)
    {
        SecondsPerBeat = 60 / (melody.BeatsPerMinute * tempo);
        Duration = melody.TotalBeats * SecondsPerBeat;
        _reference = new double[(int)Math.Ceiling(Duration / PitchTracker.Hop)];
        Array.Fill(_reference, double.NaN);
        foreach (MelodyNote note in melody.Notes)
        {
            int end = Math.Min(_reference.Length, (int)(note.EndBeat * SecondsPerBeat / PitchTracker.Hop));
            for (int i = (int)(note.StartBeat * SecondsPerBeat / PitchTracker.Hop); i < end; i++)
            {
                _reference[i] = note.Midi;
            }
        }
    }

    public double SecondsPerBeat { get; }

    public double Duration { get; }

    /// <summary>Scores the part of the song between two song times (seconds, 0 = first note).</summary>
    public SongScore Score(IReadOnlyList<PitchFrame> frames, double from, double to)
    {
        int first = Math.Max(0, (int)(from / PitchTracker.Hop));
        int last = Math.Min(_reference.Length, (int)(to / PitchTracker.Hop));
        if (last <= first)
        {
            return default;
        }

        int before = (int)Math.Round(-MinLag / PitchTracker.Hop);
        int after = (int)Math.Round(MaxLag / PitchTracker.Hop);
        double[] sung = new double[last - first + before + after];
        Array.Fill(sung, double.NaN);
        for (int i = frames.Count - 1; i >= 0; i--)
        {
            int slot = (int)Math.Round(frames[i].Time / PitchTracker.Hop) - first + before;
            if (slot >= 0 && slot < sung.Length)
            {
                sung[slot] = frames[i].Midi;
            }
        }

        SongScore best = default;
        for (int shift = 0; shift <= before + after; shift += 2)
        {
            SongScore candidate = ScoreShifted(sung, shift, first, last, (shift - before) * PitchTracker.Hop);
            if (candidate.Score > best.Score)
            {
                best = candidate;
            }
        }

        return best;
    }

    private SongScore ScoreShifted(double[] sung, int shift, int first, int last, double lag)
    {
        var reference = new List<double>(last - first);
        var offsets = new List<double>(last - first);
        var voice = new List<double>(last - first);
        int expected = 0;
        for (int i = first; i < last; i++)
        {
            if (double.IsNaN(_reference[i]))
            {
                continue;
            }

            expected++;
            double heard = sung[i - first + shift];
            if (!double.IsNaN(heard))
            {
                reference.Add(_reference[i]);
                offsets.Add(heard - _reference[i]);
                voice.Add(heard);
            }
        }

        if (expected == 0 || offsets.Count < 10)
        {
            return default;
        }

        double[] sorted = offsets.ToArray();
        Array.Sort(sorted);
        double key = sorted[sorted.Length / 2];

        double accuracy = 0;
        for (int i = 0; i < offsets.Count; i++)
        {
            double error = offsets[i] - key;

            // Pitch detectors sometimes report the octave above or below: forgive exactly that.
            if (Math.Abs(Math.Abs(error) - 12) < 1.5)
            {
                error -= 12 * Math.Sign(error);
            }

            // Kept within bounds so that a few stray frames cannot ruin the contour.
            offsets[i] = Math.Clamp(error, -6, 6);
            accuracy += Math.Clamp((WorstError - Math.Abs(error)) / (WorstError - PerfectError), 0, 1);
        }

        accuracy /= offsets.Count;
        double coverage = (double)offsets.Count / expected;
        double contour = Contour(reference, offsets);
        if (!double.IsNaN(contour) && Spread(voice) < Spread(reference) / 2)
        {
            // Droning on one note: only the forgiven octaves made it look like the tune.
            contour = 0;
        }

        // While the tune itself stays on one note (the first bars of Jingle Bells) there is no contour to judge.
        double fit = double.IsNaN(contour) ? accuracy : (accuracy + contour) / 2;
        double score = Math.Min(1, coverage / FullCoverage) * fit;
        return new SongScore(score, coverage, accuracy, double.IsNaN(contour) ? 0 : contour, key, lag);
    }

    private static double Spread(List<double> values)
    {
        double mean = 0;
        foreach (double value in values)
        {
            mean += value / values.Count;
        }

        double squares = 0;
        foreach (double value in values)
        {
            squares += (value - mean) * (value - mean);
        }

        return Math.Sqrt(squares / values.Count);
    }

    /// <summary>Correlation between the tune and what was sung (the tune plus the errors), negatives cut to 0.</summary>
    private static double Contour(List<double> reference, List<double> errors)
    {
        double meanA = 0;
        double meanB = 0;
        for (int i = 0; i < reference.Count; i++)
        {
            meanA += reference[i];
            meanB += reference[i] + errors[i];
        }

        meanA /= reference.Count;
        meanB /= reference.Count;
        double ab = 0;
        double aa = 0;
        double bb = 0;
        for (int i = 0; i < reference.Count; i++)
        {
            double a = reference[i] - meanA;
            double b = reference[i] + errors[i] - meanB;
            ab += a * b;
            aa += a * a;
            bb += b * b;
        }

        if (aa / reference.Count < 0.25)
        {
            return double.NaN;
        }

        return bb < 1e-9 ? 0 : Math.Max(0, ab / Math.Sqrt(aa * bb));
    }
}
