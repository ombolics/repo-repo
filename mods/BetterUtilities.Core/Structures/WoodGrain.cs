using System;

namespace BetterUtilities.Core.Structures;

/// <summary>The texture of old planks in coarse pixels, like the decoy's dirt. The grain runs along X; it repeats without a seam.</summary>
public static class WoodGrain
{
    public const int Size = 64;

    /// <summary>Brightness per pixel, 0 to 1, to be tinted by the paint.</summary>
    public static float[,] Make()
    {
        var random = new Random(5);
        var shade = new float[Size, Size];
        float row = 0.85f;
        for (int y = 0; y < Size; y++)
        {
            row += (((0.6f + (0.4f * (float)random.NextDouble())) - row) * 0.55f) + (0.06f * (float)random.NextDouble());
            double phase = random.NextDouble() * 2 * Math.PI;
            for (int x = 0; x < Size; x++)
            {
                float wave = 0.05f * (float)Math.Sin((2 * Math.PI * 2 * x / Size) + phase);
                shade[x, y] = row + wave - (0.07f * (float)random.NextDouble());
            }
        }

        // Dark cracks along the grain.
        for (int i = 0; i < 15; i++)
        {
            int x = random.Next(Size);
            int y = random.Next(Size);
            for (int length = random.Next(8, 34); length > 0; length--)
            {
                shade[x++ % Size, y % Size] = 0.3f;
                y += random.Next(14) == 0 ? 1 : 0;
            }
        }

        // Two knots.
        foreach ((int cx, int cy) in new[] { (14, 18), (45, 47) })
        {
            for (int x = -5; x <= 5; x++)
            {
                for (int y = -3; y <= 3; y++)
                {
                    double ring = Math.Sqrt((x * x * 0.4) + (y * y));
                    if (ring < 3.2)
                    {
                        shade[(cx + x + Size) % Size, (cy + y + Size) % Size] = (int)ring % 2 == 0 ? 0.36f : 0.62f;
                    }
                }
            }
        }

        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                shade[x, y] = (float)Math.Round(Math.Min(1f, Math.Max(0.2f, shade[x, y])) * 12f) / 12f;
            }
        }

        return shade;
    }
}
