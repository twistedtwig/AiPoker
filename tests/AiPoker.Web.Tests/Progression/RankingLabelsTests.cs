using AiPoker.Contracts.Progression;
using AiPoker.Web.Progression;

namespace AiPoker.Web.Tests.Progression;

public class RankingLabelsTests
{
    [TestCase(RankingMetrics.Xp, "XP")]
    [TestCase(RankingMetrics.PercentHandsWon, "% hands won")]
    [TestCase(RankingMetrics.LargestPot, "Largest pot won")]
    [TestCase(RankingMetrics.MostWon, "Most credits won")]
    [TestCase("Other", "Other")]
    public void DescribeMetric_GivenMetric_ReturnsLabel(string metric, string expected)
    {
        RankingLabels.DescribeMetric(metric).ShouldBe(expected);
    }

    [TestCase(RankingPeriods.AllTime, "All time")]
    [TestCase(RankingPeriods.Year, "This year")]
    [TestCase(RankingPeriods.Month, "This month")]
    [TestCase(RankingPeriods.Week, "This week")]
    [TestCase(RankingPeriods.Day, "Today")]
    public void DescribePeriod_GivenPeriod_ReturnsLabel(string period, string expected)
    {
        RankingLabels.DescribePeriod(period).ShouldBe(expected);
    }

    [TestCase(RankingMetrics.PercentHandsWon, "42.456", "42.5%")]
    [TestCase(RankingMetrics.Xp, "1234.56", "1,234.6")]
    [TestCase(RankingMetrics.MostWon, "-1500", "-1,500")]
    [TestCase(RankingMetrics.LargestPot, "800", "800")]
    public void FormatValue_GivenMetric_FormatsValue(string metric, string value, string expected)
    {
        RankingLabels.FormatValue(metric, decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ShouldBe(expected);
    }
}
