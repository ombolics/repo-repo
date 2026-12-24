using System;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Structures;

/// <summary>The sounds of the structures, computed with the decoy's tools so that both sound like the same cheap toy maker.</summary>
public static class StructureSounds
{
    /// <summary>A spring lets go, then planks and tin slap into place.</summary>
    public static float[] Unfold(int seed)
    {
        var random = new Random(seed);
        float[] buffer = SoundLab.Buffer(1.25f);
        float spring = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float t = i / (float)SoundLab.SampleRate;
            float wobble = (float)Math.Sin(2 * Math.PI * 21f * t);
            spring += (150f + (230f * Math.Min(1f, t / StructureLife.UnfoldSeconds)) + (45f * wobble)) / SoundLab.SampleRate;
            buffer[i] = SoundLab.Triangle(spring) * 0.4f * (float)Math.Exp(-t * 2.4f) * Math.Min(1f, t * 40f);
        }

        for (float t = 0.05f; t < 0.8f; t += 0.085f)
        {
            SoundLab.AddClick(buffer, t, 0.4f, random);
            AddKnock(buffer, t + 0.02f, 0.45f, 210f + (90f * (float)random.NextDouble()), random);
        }

        AddKnock(buffer, 0.88f, 1.1f, 130f, random);
        SoundLab.AddClank(buffer, 0.89f, 0.45f, 340f, random);
        return SoundLab.Finish(buffer, 0.9f, 40, 2);
    }

    /// <summary>Wood under strain: it sticks and slips, faster and higher while it bends.</summary>
    public static float[] Creak(int seed)
    {
        var random = new Random(seed);
        float[] buffer = SoundLab.Buffer(0.75f + (0.35f * (float)random.NextDouble()));
        var body = new[] { new SoundLab.Resonator(), new SoundLab.Resonator(), new SoundLab.Resonator() };
        float tone = 0.85f + (0.4f * (float)random.NextDouble());
        float untilSlip = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float x = i / (float)buffer.Length;
            float bend = (float)Math.Sin(Math.PI * Math.Pow(x, 1.4));
            float strike = 0f;
            untilSlip -= 1f;
            if (untilSlip <= 0f)
            {
                strike = 0.7f + (0.6f * (float)random.NextDouble());
                float rate = (28f + (95f * bend)) * tone;
                untilSlip = SoundLab.SampleRate / rate * (0.8f + (0.4f * (float)random.NextDouble()));
            }

            float value = body[0].Next(strike, (380f + (160f * bend)) * tone, 60f)
                + (0.7f * body[1].Next(strike, (930f + (240f * bend)) * tone, 90f))
                + (0.4f * body[2].Next(strike, 1900f * tone, 160f));
            buffer[i] = value * (0.15f + bend);
        }

        return SoundLab.Finish(buffer, 0.8f, 40, 1);
    }

    /// <summary>Everything gives way: cracks, falling planks, tin, a dull thud.</summary>
    public static float[] Collapse(int seed)
    {
        var random = new Random(seed);
        float[] buffer = SoundLab.Buffer(1.9f);
        AddCrack(buffer, 0f, 1f, random);
        AddCrack(buffer, 0.09f, 0.8f, random);
        AddCrack(buffer, 0.2f, 0.6f, random);
        AddKnock(buffer, 0.34f, 1.6f, 62f, random);
        float at = 0.3f;
        for (int i = 0; i < 11; i++)
        {
            float loud = 0.9f * (float)Math.Exp(-i * 0.17f);
            AddKnock(buffer, at, loud, 150f + (230f * (float)random.NextDouble()), random);
            at += 0.045f + (0.11f * (float)random.NextDouble());
        }

        SoundLab.AddClank(buffer, 0.42f, 0.5f, 290f, random);
        SoundLab.AddClank(buffer, 0.78f, 0.28f, 520f, random);
        return SoundLab.Finish(buffer, 0.95f, 40, 2);
    }

    /// <summary>A dry knock of wood on something.</summary>
    private static void AddKnock(float[] buffer, float at, float volume, float pitch, Random random)
    {
        int start = (int)(at * SoundLab.SampleRate);
        for (int i = 0; i < SoundLab.SampleRate / 4 && start + i < buffer.Length; i++)
        {
            float t = i / (float)SoundLab.SampleRate;
            double value = Math.Sin(2 * Math.PI * pitch * t) * Math.Exp(-t * 34f)
                + (0.5 * Math.Sin(2 * Math.PI * pitch * 2.71 * t) * Math.Exp(-t * 60f))
                + (0.35 * SoundLab.Noise(random) * Math.Exp(-t * 210f));
            buffer[start + i] += (float)value * volume;
        }
    }

    /// <summary>A splitting plank: a handful of tiny snaps right after each other.</summary>
    private static void AddCrack(float[] buffer, float at, float volume, Random random)
    {
        for (int snap = 0; snap < 6; snap++)
        {
            int start = (int)((at + (0.055f * (float)random.NextDouble())) * SoundLab.SampleRate);
            float sharp = 260f + (300f * (float)random.NextDouble());
            for (int i = 0; i < 700 && start + i < buffer.Length; i++)
            {
                buffer[start + i] += SoundLab.Noise(random) * volume * 0.8f * (float)Math.Exp(-i * sharp / SoundLab.SampleRate);
            }
        }

        AddKnock(buffer, at, volume * 0.8f, 420f, random);
    }
}
