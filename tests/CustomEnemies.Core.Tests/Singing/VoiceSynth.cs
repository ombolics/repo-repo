using System;
using System.Collections.Generic;
using CustomEnemies.Core.Singing;

namespace CustomEnemies.Core.Tests.Singing;

/// <summary>A crude voice: a buzzy tone with vibrato, noise and a gap where each syllable's consonant would be.</summary>
internal static class VoiceSynth
{
    public const int Rate = 48000;

    /// <summary>Renders the tune; <paramref name="pitch"/> turns a note and the seconds into it into the sung MIDI pitch.</summary>
    public static float[] Sing(Melody melody, Func<MelodyNote, double, double> pitch, double delay = 0, double tempo = 1)
    {
        double beat = 60 / (melody.BeatsPerMinute * tempo);
        var samples = new float[(int)(((melody.TotalBeats * beat) + 2) * Rate)];
        var random = new Random(1);
        foreach (MelodyNote note in melody.Notes)
        {
            double phase = 0;
            int start = (int)(((note.StartBeat * beat) + delay) * Rate);
            int length = (int)(note.Beats * beat * Rate);
            int consonant = Rate * 45 / 1000;
            for (int i = Math.Max(consonant, -start); i < length && start + i < samples.Length; i++)
            {
                double seconds = (double)i / Rate;
                double midi = pitch(note, seconds) + (0.25 * Math.Sin(2 * Math.PI * 5.5 * seconds));
                phase += 440 * Math.Pow(2, (midi - 69) / 12) / Rate;
                double value = 0;
                for (int harmonic = 1; harmonic <= 6; harmonic++)
                {
                    value += Math.Sin(2 * Math.PI * phase * harmonic) / harmonic;
                }

                samples[start + i] = (float)((value * 0.08) + ((random.NextDouble() - 0.5) * 0.01));
            }
        }

        return samples;
    }

    /// <summary>Runs a recording through the tracker and the judge in 20 ms chunks, like the game's voice chat does.</summary>
    public static SingingJudge Perform(Melody melody, float[] samples, int rate = Rate, double threshold = 0.55)
    {
        var judge = new SingingJudge(new SongScorer(melody), threshold, patience: 3);
        var tracker = new PitchTracker(rate);
        int chunk = rate / 50;
        var buffer = new float[chunk];
        for (int position = 0; !judge.IsFinished; position += chunk)
        {
            Array.Clear(buffer);
            if (position < samples.Length)
            {
                Array.Copy(samples, position, buffer, 0, Math.Min(chunk, samples.Length - position));
            }

            double time = (double)(position + chunk) / rate;
            var frames = new List<PitchFrame>();
            tracker.Push(buffer, chunk, time, frames);
            judge.Advance(time, frames);
        }

        return judge;
    }
}
