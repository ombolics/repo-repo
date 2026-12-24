using System;
using System.Collections.Generic;

namespace BetterUtilities.Core.Decoy;

/// <summary>
/// The decoy's sounds, computed instead of shipped as files: a tin toy with a bad loudspeaker. Everything goes through the
/// same low sample rate and coarse steps, which gives it the worn, lo-fi tone of the game's robots. The same seed always gives
/// the same sound. Samples are mono, -1 to 1.
/// </summary>
public static class SoundLab
{
    public const int SampleRate = 22050;

    // Three resonances of the voice per vowel, in Hz.
    private static readonly float[][] _vowels =
    {
        new[] { 750f, 1250f, 2600f }, // a
        new[] { 420f, 2100f, 2800f }, // e
        new[] { 480f, 900f, 2500f },  // o
        new[] { 300f, 2400f, 3100f }, // i
        new[] { 340f, 750f, 2400f },  // u
    };

    /// <summary>The arm swings and the toy flies off.</summary>
    public static float[] Throw(int seed)
    {
        var random = new Random(seed);
        float[] buffer = Buffer(0.38f);
        var filter = new Resonator();
        for (int i = 0; i < buffer.Length; i++)
        {
            float x = i / (float)buffer.Length;
            float swell = (float)Math.Sin(Math.PI * Math.Pow(x, 0.7));
            buffer[i] = filter.Next(Noise(random), 500f + (1500f * swell), 700f) * swell * swell;
        }

        return Finish(buffer, 0.7f, 64, 1);
    }

    /// <summary>Tin on a hard floor.</summary>
    public static float[] Clank(int seed)
    {
        var random = new Random(seed);
        float[] buffer = Buffer(0.5f);
        AddClank(buffer, 0f, 1f, 420f + (90f * (float)random.NextDouble()), random);
        AddClank(buffer, 0.13f, 0.4f, 560f, random);
        return Finish(buffer, 0.85f, 48, 1);
    }

    /// <summary>The spring catches: a ratchet that gets faster and a motor that comes up.</summary>
    public static float[] WindUp(int seed)
    {
        var random = new Random(seed);
        float[] buffer = Buffer(0.6f);
        float phase = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float x = i / (float)buffer.Length;
            phase += (120f + (520f * x * x)) / SampleRate;
            buffer[i] = Square(phase) * 0.22f * x;
        }

        for (float t = 0f, gap = 0.09f; t < 0.56f; t += gap, gap = Math.Max(0.025f, gap * 0.86f))
        {
            AddClick(buffer, t, 0.8f, random);
        }

        return Finish(buffer, 0.6f, 40, 2);
    }

    /// <summary>The bait itself: an excited robot voice that babbles for attention while the works rattle.</summary>
    public static float[] Babble(int seed)
    {
        var random = new Random(seed);
        int syllables = 3 + random.Next(3);
        var lengths = new List<float>();
        float total = 0.05f;
        for (int s = 0; s < syllables; s++)
        {
            float length = 0.11f + (0.12f * (float)random.NextDouble()) + (s == syllables - 1 ? 0.14f : 0f);
            lengths.Add(length);
            total += length + 0.03f;
        }

        float[] buffer = Buffer(total);
        float at = 0f;
        float basePitch = 260f + (90f * (float)random.NextDouble());
        for (int s = 0; s < syllables; s++)
        {
            float[] vowel = _vowels[random.Next(_vowels.Length)];
            float[] next = _vowels[random.Next(_vowels.Length)];
            float from = basePitch * (0.85f + (0.5f * (float)random.NextDouble()));
            float to = from * (s == syllables - 1 ? 1.45f : 0.8f + (0.4f * (float)random.NextDouble()));
            AddSyllable(buffer, at, lengths[s], vowel, next, from, to);
            at += lengths[s] + 0.03f;
        }

        for (float t = 0f; t < total - 0.03f; t += 0.075f)
        {
            AddClick(buffer, t, 0.12f, random);
        }

        return Finish(buffer, 0.9f, 28, 2);
    }

    /// <summary>The end: crushed tin, a spring that jumps out and a last sigh of the motor.</summary>
    public static float[] Break(int seed)
    {
        var random = new Random(seed);
        float[] buffer = Buffer(1.1f);
        AddClank(buffer, 0f, 1f, 310f, random);
        AddClank(buffer, 0.06f, 0.7f, 470f, random);
        AddClank(buffer, 0.21f, 0.35f, 690f, random);
        float spring = 0f;
        float motor = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float t = i / (float)SampleRate;
            float crush = (float)Math.Exp(-t * 16f);
            buffer[i] += Noise(random) * crush * 0.8f;

            // The spring: a tone that wobbles slower and slower.
            float wobble = (float)Math.Sin(2 * Math.PI * ((26f * t) - (9f * t * t)));
            spring += (190f + (110f * wobble)) / SampleRate;
            buffer[i] += Triangle(spring) * 0.6f * (float)Math.Exp(-t * 3.6f) * Math.Min(1f, t * 25f);

            motor += Math.Max(30f, 420f - (480f * t)) / SampleRate;
            buffer[i] += Square(motor) * 0.12f * (float)Math.Exp(-t * 3f);
        }

        return Finish(buffer, 0.95f, 32, 2);
    }

    /// <summary>For the owner only: a new decoy is ready.</summary>
    public static float[] Ready()
    {
        float[] buffer = Buffer(0.34f);
        AddBeep(buffer, 0f, 0.12f, 587f);
        AddBeep(buffer, 0.13f, 0.2f, 880f);
        return Finish(buffer, 0.5f, 24, 2);
    }

    /// <summary>For the owner only: not ready yet.</summary>
    public static float[] Refuse()
    {
        float[] buffer = Buffer(0.24f);
        AddBeep(buffer, 0f, 0.09f, 196f);
        AddBeep(buffer, 0.11f, 0.12f, 147f);
        return Finish(buffer, 0.5f, 24, 2);
    }

    internal static float[] Buffer(float seconds) => new float[(int)(seconds * SampleRate)];

    internal static float Noise(Random random) => (float)((random.NextDouble() * 2) - 1);

    private static float Square(float phase) => phase - (float)Math.Floor(phase) < 0.5f ? 1f : -1f;

    internal static float Triangle(float phase)
    {
        float x = phase - (float)Math.Floor(phase);
        return (4f * Math.Abs(x - 0.5f)) - 1f;
    }

    internal static void AddClick(float[] buffer, float at, float volume, Random random)
    {
        int start = (int)(at * SampleRate);
        for (int i = 0; i < 260 && start + i < buffer.Length; i++)
        {
            float t = i / (float)SampleRate;
            float ring = (float)Math.Sin(2 * Math.PI * 2900f * t);
            buffer[start + i] += ((0.5f * Noise(random)) + ring) * volume * (float)Math.Exp(-t * 480f);
        }
    }

    internal static void AddClank(float[] buffer, float at, float volume, float pitch, Random random)
    {
        // The overtones of a struck can are not in tune with each other; that is what makes it sound like metal.
        float[] ratios = { 1f, 1.58f, 2.41f, 3.17f, 4.63f, 6.2f };
        int start = (int)(at * SampleRate);
        for (int i = 0; start + i < buffer.Length; i++)
        {
            float t = i / (float)SampleRate;
            float value = Noise(random) * (float)Math.Exp(-t * 180f);
            for (int r = 0; r < ratios.Length; r++)
            {
                value += (float)(Math.Sin(2 * Math.PI * pitch * ratios[r] * t) * Math.Exp(-t * (9f + (5f * r)))) * 0.45f / (1f + (0.4f * r));
            }

            buffer[start + i] += value * volume;
        }
    }

    private static void AddBeep(float[] buffer, float at, float length, float pitch)
    {
        int start = (int)(at * SampleRate);
        int count = (int)(length * SampleRate);
        for (int i = 0; i < count && start + i < buffer.Length; i++)
        {
            float x = i / (float)count;
            buffer[start + i] += Triangle(pitch * i / SampleRate) * Math.Min(1f, x * 20f) * (1f - x);
        }
    }

    private static void AddSyllable(float[] buffer, float at, float length, float[] from, float[] to, float pitchFrom, float pitchTo)
    {
        int start = (int)(at * SampleRate);
        int count = (int)(length * SampleRate);
        var filters = new[] { new Resonator(), new Resonator(), new Resonator() };
        float phase = 0f;
        for (int i = 0; i < count && start + i < buffer.Length; i++)
        {
            float x = i / (float)count;
            float pitch = pitchFrom + ((pitchTo - pitchFrom) * x);
            phase += pitch / SampleRate;
            float saw = 2f * (phase - (float)Math.Floor(phase)) - 1f;
            float voice = 0f;
            for (int f = 0; f < filters.Length; f++)
            {
                float centre = from[f] + ((to[f] - from[f]) * x);
                voice += filters[f].Next(saw, centre, 90f + (60f * f)) / (1f + (0.5f * f));
            }

            float shape = Math.Min(1f, x * 12f) * Math.Min(1f, (1f - x) * 6f);
            buffer[start + i] += voice * shape;
        }
    }

    /// <summary>Loudness, the cheap loudspeaker (coarse steps, held samples) and click-free ends.</summary>
    internal static float[] Finish(float[] buffer, float peak, int levels, int hold)
    {
        float loudest = 0f;
        foreach (float value in buffer)
        {
            loudest = Math.Max(loudest, Math.Abs(value));
        }

        float gain = loudest > 0f ? 1f / loudest : 0f;
        int fade = Math.Min(buffer.Length / 4, SampleRate / 100);
        float held = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            if (i % hold == 0)
            {
                held = (float)Math.Round(buffer[i] * gain * levels) / levels;
            }

            float edge = Math.Min(1f, Math.Min(i, buffer.Length - 1 - i) / (float)fade);
            buffer[i] = held * peak * edge;
        }

        return buffer;
    }

    /// <summary>A band-pass filter whose centre may move while it runs.</summary>
    internal sealed class Resonator
    {
        private float _y1;
        private float _y2;

        public float Next(float input, float centre, float width)
        {
            double r = Math.Exp(-Math.PI * width / SampleRate);
            double angle = 2 * Math.PI * centre / SampleRate;
            float y = (float)(((1 - (r * r)) * input) + (2 * r * Math.Cos(angle) * _y1) - (r * r * _y2));
            _y2 = _y1;
            _y1 = y;
            return y;
        }
    }
}
