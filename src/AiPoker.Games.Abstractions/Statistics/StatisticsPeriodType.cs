namespace AiPoker.Games.Abstractions.Statistics;

/// <summary>
/// The buckets statistics are rolled up into. Weeks are ISO weeks starting on Monday (UTC). Days and weeks are summed
/// from raw facts and days; months from days; years from months; all-time from years.
/// </summary>
public enum StatisticsPeriodType
{
    Day = 0,
    Week = 1,
    Month = 2,
    Year = 3,
    AllTime = 4,
}

public static class StatisticsPeriods
{
    /// <summary>All-time rows use this start date so every row has one.</summary>
    public static readonly DateOnly AllTimeStart = new(2000, 1, 1);

    public static DateOnly GetPeriodStart(StatisticsPeriodType periodType, DateOnly day)
    {
        return periodType switch
        {
            StatisticsPeriodType.Day => day,
            StatisticsPeriodType.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            StatisticsPeriodType.Month => new DateOnly(day.Year, day.Month, 1),
            StatisticsPeriodType.Year => new DateOnly(day.Year, 1, 1),
            StatisticsPeriodType.AllTime => AllTimeStart,
            _ => throw new ArgumentOutOfRangeException(nameof(periodType), periodType, null),
        };
    }

    /// <summary>The first day after the period that starts on <paramref name="periodStart"/>.</summary>
    public static DateOnly GetPeriodEnd(StatisticsPeriodType periodType, DateOnly periodStart)
    {
        return periodType switch
        {
            StatisticsPeriodType.Day => periodStart.AddDays(1),
            StatisticsPeriodType.Week => periodStart.AddDays(7),
            StatisticsPeriodType.Month => periodStart.AddMonths(1),
            StatisticsPeriodType.Year => periodStart.AddYears(1),
            StatisticsPeriodType.AllTime => DateOnly.MaxValue,
            _ => throw new ArgumentOutOfRangeException(nameof(periodType), periodType, null),
        };
    }

    public static DateOnly ToDay(DateTimeOffset moment)
    {
        return DateOnly.FromDateTime(moment.UtcDateTime);
    }
}

/// <summary>The key every period statistics table shares, so one roll-up routine can serve them all.</summary>
public interface IPeriodStatisticsRow
{
    Guid Id { get; set; }

    Guid PersonaId { get; set; }

    Guid GameTypeId { get; set; }

    Guid AreaId { get; set; }

    StatisticsPeriodType PeriodType { get; set; }

    DateOnly PeriodStart { get; set; }

    DateTimeOffset UpdatedUtc { get; set; }
}
