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
