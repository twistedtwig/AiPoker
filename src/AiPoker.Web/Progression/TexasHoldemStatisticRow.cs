using AiPoker.Contracts.Progression;

namespace AiPoker.Web.Progression;

/// <summary>One row of the Texas Hold'em statistics table on a persona profile.</summary>
public sealed record TexasHoldemStatisticRow(string Label, Func<TexasHoldemStatisticsDto, decimal?> Select, bool IsPercent)
{
    public string Format(TexasHoldemStatisticsDto? statistics)
    {
        return statistics is null ? StatisticFormat.Missing : StatisticFormat.Format(Select(statistics), IsPercent);
    }
}
