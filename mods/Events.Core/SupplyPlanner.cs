using System;

namespace Events.Core;

/// <summary>How much loot a geyser throws and how much of it the squad must catch. The loot is real money, so it is capped.</summary>
public static class SupplyPlanner
{
    /// <summary>Highest value the geyser may add to a level: a share of the level's total valuables value.</summary>
    public static int Budget(int levelHaulGoalMax, float share)
    {
        if (levelHaulGoalMax <= 0 || !(share > 0f))
        {
            return 0;
        }

        double budget = Math.Floor(levelHaulGoalMax * (double)Math.Min(share, 1f));
        return (int)Math.Min(budget, int.MaxValue);
    }

    /// <summary>How many items to spawn: as many as the budget buys at the average item value, within [1, <paramref name="maxItems"/>].</summary>
    public static int ItemCount(int budget, int averageItemValue, int maxItems)
    {
        if (budget <= 0 || averageItemValue <= 0 || maxItems <= 0)
        {
            return 0;
        }

        return Math.Max(1, Math.Min(maxItems, budget / averageItemValue));
    }

    /// <summary>Value the carts must hold to win: <c>ceil(supply x ratio)</c>, never more than the supply itself.</summary>
    public static int Needed(int supply, float catchRatio)
    {
        if (supply <= 0 || !(catchRatio > 0f))
        {
            return 0;
        }

        double needed = Math.Ceiling(supply * (double)Math.Min(catchRatio, 1f));
        return (int)Math.Min(needed, supply);
    }
}
