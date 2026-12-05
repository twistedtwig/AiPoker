namespace AiPoker.Application.Progression;

/// <summary>
/// Every number in the XP and level system, in one place so it can be rebalanced. Bump <see cref="RuleVersion"/> when
/// changing them; the rebuild job recalculates stored awards with the current rules.
/// </summary>
public static class XpRules
{
    public const int RuleVersion = 1;

    public const int HandWonXp = 1;

    public const int SessionWonXp = 50;

    /// <summary>A session must have more than this many hands to count as winning a game.</summary>
    public const int SessionMinimumHands = 20;

    public const int LevelGap = 3;

    /// <summary>Opponents averaging <see cref="LevelGap"/> or more levels lower: 90% less XP.</summary>
    public const decimal LowerLevelOpponentsMultiplier = 0.1m;

    /// <summary>Opponents averaging <see cref="LevelGap"/> or more levels higher: 50% more XP.</summary>
    public const decimal HigherLevelOpponentsMultiplier = 1.5m;

    /// <summary>XP is worth 100% when earned and falls in a straight line to 0% at this age.</summary>
    public const int DecayDays = 365;

    /// <summary>XP needed to go from level n to n + 1, for the first levels; every later level needs <see cref="XpPerLevelAfterTable"/>.</summary>
    public static readonly IReadOnlyList<int> XpToNextLevel = [100, 200, 500];

    public const int XpPerLevelAfterTable = 500;

    public static decimal GetMultiplier(int personaLevel, double opponentAverageLevel)
    {
        if (opponentAverageLevel <= personaLevel - LevelGap)
        {
            return LowerLevelOpponentsMultiplier;
        }

        if (opponentAverageLevel >= personaLevel + LevelGap)
        {
            return HigherLevelOpponentsMultiplier;
        }

        return 1m;
    }

    /// <summary>How much of XP earned <paramref name="ageInDays"/> days ago still counts.</summary>
    public static decimal GetDecayFactor(int ageInDays)
    {
        if (ageInDays <= 0)
        {
            return 1m;
        }

        if (ageInDays >= DecayDays)
        {
            return 0m;
        }

        return 1m - ((decimal)ageInDays / DecayDays);
    }
}
