using AiPoker.Contracts.Progression;
using AiPoker.Web.Progression;

namespace AiPoker.Web.Tests.Progression;

public class StatisticFormatTests
{
    [TestCase(null, true, "–")]
    [TestCase("25.55", true, "25.6%")]
    [TestCase("0", true, "0%")]
    [TestCase("1.5", false, "1.5")]
    [TestCase("-12.345", false, "-12.35")]
    public void Format_GivenValue_FormatsOrShowsDash(string? value, bool isPercent, string expected)
    {
        decimal? number = value is null ? null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        StatisticFormat.Format(number, isPercent).ShouldBe(expected);
    }

    [Test]
    public void FormatDateTime_GivenNull_ReturnsDash()
    {
        StatisticFormat.FormatDateTime(null).ShouldBe("–");
    }

    [Test]
    public void FormatDateTime_GivenOffset_FormatsInUtc()
    {
        StatisticFormat.FormatDateTime(new DateTimeOffset(2026, 3, 9, 14, 30, 0, TimeSpan.FromHours(2))).ShouldBe("2026-03-09 12:30");
    }

    [TestCase(0, 25, 1)]
    [TestCase(25, 25, 1)]
    [TestCase(26, 25, 2)]
    [TestCase(10, 0, 1)]
    public void CountPages_GivenTotals_ReturnsPageCount(int totalCount, int pageSize, int expected)
    {
        Paging.CountPages(totalCount, pageSize).ShouldBe(expected);
    }

    [Test]
    public void TexasHoldemStatisticRowFormat_GivenMissingPeriod_ReturnsDash()
    {
        TexasHoldemStatisticRows.All[1].Format(null).ShouldBe("–");
    }

    [Test]
    public void TexasHoldemStatisticRows_GivenStatistics_SelectsEachValue()
    {
        var statistics = new TexasHoldemStatisticsDto("AllTime", new DateOnly(2026, 1, 1), 120, 22.5m, null, 30m, null, null, 40m, 20m, null, null, null, null, 5m, 10m, 1.25m, 3m, 2m);

        var formatted = TexasHoldemStatisticRows.All.ToDictionary(row => row.Label, row => row.Format(statistics));

        formatted["Hands dealt"].ShouldBe("120");
        formatted["Hands entered"].ShouldBe("22.5%");
        formatted["Bet % before the flop"].ShouldBe("–");
        formatted["Bet % on the flop"].ShouldBe("30%");
        formatted["Checks"].ShouldBe("40%");
        formatted["Chasing the river"].ShouldBe("5%");
        formatted["Chip efficiency (net chips per hand)"].ShouldBe("1.25");
        formatted["Flops seen per hand won"].ShouldBe("2");
    }
}
