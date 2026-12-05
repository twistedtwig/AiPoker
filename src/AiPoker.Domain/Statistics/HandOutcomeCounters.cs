namespace AiPoker.Domain.Statistics;

/// <summary>
/// Game-independent hand outcome counters. Only additive integers (and a maximum) are stored, so periods can be summed
/// into bigger periods exactly. Percentages and averages are calculated when read.
/// </summary>
public abstract class HandOutcomeCounters
{
    public int HandsPlayed { get; set; }

    /// <summary>Hands where the persona received at least part of a pot.</summary>
    public int HandsWon { get; set; }

    /// <summary>Hands where the persona finished with fewer chips than they started with.</summary>
    public int HandsLost { get; set; }

    public long SumPotSize { get; set; }

    /// <summary>Total chips received from pots (gross).</summary>
    public long SumAmountWon { get; set; }

    /// <summary>Chips finished with minus chips started with, summed over hands.</summary>
    public long SumNetCredits { get; set; }

    public long SumPlayersAtStart { get; set; }

    public long SumPlayersAtEnd { get; set; }

    public long LargestPotWon { get; set; }

    public void Add(HandOutcomeCounters other)
    {
        HandsPlayed += other.HandsPlayed;
        HandsWon += other.HandsWon;
        HandsLost += other.HandsLost;
        SumPotSize += other.SumPotSize;
        SumAmountWon += other.SumAmountWon;
        SumNetCredits += other.SumNetCredits;
        SumPlayersAtStart += other.SumPlayersAtStart;
        SumPlayersAtEnd += other.SumPlayersAtEnd;
        LargestPotWon = Math.Max(LargestPotWon, other.LargestPotWon);
    }

    public void AddHand(HandResult result)
    {
        HandsPlayed++;
        HandsWon += result.IsWinner ? 1 : 0;
        HandsLost += result.NetCredits < 0 ? 1 : 0;
        SumPotSize += result.PotTotal;
        SumAmountWon += result.AmountWon;
        SumNetCredits += result.NetCredits;
        SumPlayersAtStart += result.PlayersAtStart;
        SumPlayersAtEnd += result.PlayersAtEnd;
        if (result.IsWinner)
        {
            LargestPotWon = Math.Max(LargestPotWon, result.PotTotal);
        }
    }

    public void Reset()
    {
        HandsPlayed = 0;
        HandsWon = 0;
        HandsLost = 0;
        SumPotSize = 0;
        SumAmountWon = 0;
        SumNetCredits = 0;
        SumPlayersAtStart = 0;
        SumPlayersAtEnd = 0;
        LargestPotWon = 0;
    }
}
