using System.Globalization;
using AiPoker.Contracts.Progression;

namespace AiPoker.Web.Progression;

public static class RankingLabels
{
    public static string DescribeMetric(string metric)
    {
        return metric switch
        {
            RankingMetrics.Xp => "XP",
            RankingMetrics.PercentHandsWon => "% hands won",
            RankingMetrics.LargestPot => "Largest pot won",
            RankingMetrics.MostWon => "Most credits won",
            _ => metric,
        };
    }

    public static string DescribePeriod(string period)
    {
        return period switch
        {
            RankingPeriods.AllTime => "All time",
            RankingPeriods.Year => "This year",
            RankingPeriods.Month => "This month",
            RankingPeriods.Week => "This week",
            RankingPeriods.Day => "Today",
            _ => period,
        };
    }

    public static string FormatValue(string metric, decimal value)
    {
        return metric switch
        {
            RankingMetrics.PercentHandsWon => value.ToString("0.0", CultureInfo.InvariantCulture) + "%",
            RankingMetrics.Xp => value.ToString("#,0.#", CultureInfo.InvariantCulture),
            _ => value.ToString("#,0", CultureInfo.InvariantCulture),
        };
    }
}
