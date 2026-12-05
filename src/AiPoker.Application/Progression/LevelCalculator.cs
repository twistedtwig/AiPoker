namespace AiPoker.Application.Progression;

public sealed record LevelProgress(int Level, decimal XpIntoLevel, int XpForNextLevel)
{
    public decimal PercentToNextLevel => XpForNextLevel == 0 ? 0 : Math.Round(XpIntoLevel * 100 / XpForNextLevel, 1);
}

/// <summary>Levels start at 1: 100 XP reaches level 2, 300 level 3, 800 level 4, then every 500 XP is another level.</summary>
public static class LevelCalculator
{
    public static int GetXpForNextLevel(int level)
    {
        return level - 1 < XpRules.XpToNextLevel.Count ? XpRules.XpToNextLevel[level - 1] : XpRules.XpPerLevelAfterTable;
    }

    /// <summary>Total XP needed to reach <paramref name="level"/>.</summary>
    public static decimal GetXpRequiredForLevel(int level)
    {
        var total = 0m;
        for (var current = 1; current < level; current++)
        {
            total += GetXpForNextLevel(current);
        }

        return total;
    }

    public static LevelProgress GetProgress(decimal xp)
    {
        var level = 1;
        var remaining = Math.Max(0, xp);
        while (remaining >= GetXpForNextLevel(level))
        {
            remaining -= GetXpForNextLevel(level);
            level++;
        }

        return new LevelProgress(level, remaining, GetXpForNextLevel(level));
    }

    public static int GetLevel(decimal xp)
    {
        return GetProgress(xp).Level;
    }
}
