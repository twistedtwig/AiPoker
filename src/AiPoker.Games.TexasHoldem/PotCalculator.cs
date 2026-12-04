using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem;

public sealed record PotContribution(int SeatNumber, long Amount, bool HasFolded);

public static class PotCalculator
{
    /// <summary>
    /// Splits contributions into a main pot and side pots. Each level is set by a non-folded player's total, so an
    /// all-in player can only win what each opponent matched. Folded chips stay in the pots but folded players are
    /// never eligible. Uncalled excess must be returned before calling this.
    /// </summary>
    public static IReadOnlyList<PotState> Calculate(IReadOnlyList<PotContribution> contributions)
    {
        var levels = contributions
            .Where(contribution => !contribution.HasFolded && contribution.Amount > 0)
            .Select(contribution => contribution.Amount)
            .Distinct()
            .Order()
            .ToList();

        var pots = new List<PotState>();
        var previousLevel = 0L;
        foreach (var level in levels)
        {
            var amount = contributions.Sum(contribution => Math.Clamp(contribution.Amount - previousLevel, 0, level - previousLevel));
            var eligible = contributions
                .Where(contribution => !contribution.HasFolded && contribution.Amount >= level)
                .Select(contribution => contribution.SeatNumber)
                .Order()
                .ToList();

            pots.Add(new PotState { Amount = amount, EligibleSeatNumbers = eligible });
            previousLevel = level;
        }

        var leftover = contributions.Sum(contribution => Math.Max(0, contribution.Amount - previousLevel));
        if (leftover > 0)
        {
            if (pots.Count == 0)
            {
                pots.Add(new PotState { Amount = leftover, EligibleSeatNumbers = [] });
            }
            else
            {
                pots[^1].Amount += leftover;
            }
        }

        return pots;
    }
}
