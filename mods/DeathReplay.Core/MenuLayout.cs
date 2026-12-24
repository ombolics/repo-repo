using System;
using System.Collections.Generic;
using System.Linq;

namespace DeathReplay.Core;

/// <summary>
/// Places the menu on the monitor: one row per player with a button for each death, and a "play all" button at the bottom.
/// Coordinates are from the middle of the screen, x to the right and y up.
/// </summary>
public sealed class MenuLayout
{
    private const float Title = 0.17f;
    private const float Bottom = 0.19f;
    private const float Names = 0.4f;
    private const float Margin = 0.04f;
    private const float Gap = 0.12f;
    private const float LargestRow = 0.16f;

    public MenuLayout(IReadOnlyList<int> deathsPerPlayer, float width, float height)
    {
        float left = (-width / 2f) + (width * Margin);
        float inner = width * (1f - (2f * Margin));
        float top = (height / 2f) - (height * Title);
        float row = Math.Min(height * LargestRow, height * (1f - Title - Bottom) / Math.Max(1, deathsPerPlayer.Count));
        float names = inner * Names;
        int columns = deathsPerPlayer.Count == 0 ? 0 : deathsPerPlayer.Max();
        float column = columns == 0 ? 0f : Math.Min(row * 1.3f, (inner - names) / columns);

        var labels = new List<MenuBox>();
        var buttons = new List<MenuBox>();
        for (int player = 0; player < deathsPerPlayer.Count; player++)
        {
            float y = top - (row * (player + 0.5f));
            labels.Add(new MenuBox(player, -1, left + (names / 2f), y, names, row * (1f - Gap)));
            for (int death = 0; death < deathsPerPlayer[player]; death++)
            {
                float x = left + names + (column * (death + 0.5f));
                buttons.Add(new MenuBox(player, death, x, y, column * (1f - Gap), row * (1f - Gap)));
            }
        }

        if (buttons.Count > 0)
        {
            float y = (-height / 2f) + (height * Bottom / 2f);
            buttons.Add(new MenuBox(-1, -1, 0f, y, width * 0.36f, height * Bottom * 0.62f));
        }

        Labels = labels;
        Buttons = buttons;
    }

    public IReadOnlyList<MenuBox> Labels { get; }

    /// <summary>The death buttons, then the "play all" button. Empty when there is nothing to play.</summary>
    public IReadOnlyList<MenuBox> Buttons { get; }

    /// <summary>Index of the button at a point, or -1.</summary>
    public int ButtonAt(float x, float y)
    {
        for (int i = 0; i < Buttons.Count; i++)
        {
            MenuBox box = Buttons[i];
            if (Math.Abs(x - box.X) <= box.Width / 2f && Math.Abs(y - box.Y) <= box.Height / 2f)
            {
                return i;
            }
        }

        return -1;
    }
}

/// <summary>A place on the monitor, given by its middle and size.</summary>
public sealed class MenuBox
{
    public MenuBox(int player, int death, float x, float y, float width, float height)
    {
        Player = player;
        Death = death;
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Row of the player, -1 for the "play all" button.</summary>
    public int Player { get; }

    /// <summary>Place of the death in the player's row, -1 for a name or the "play all" button.</summary>
    public int Death { get; }

    public float X { get; }

    public float Y { get; }

    public float Width { get; }

    public float Height { get; }
}
