using AiPoker.Games.Abstractions.Statistics;

namespace AiPoker.Games.TexasHoldem.Statistics;

/// <summary>Hold'em counters for a persona, game type and area over a day, week, month, year or all time.</summary>
public class TexasHoldemPeriodStatistics : TexasHoldemCounters, IPeriodStatisticsRow
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public Guid GameTypeId { get; set; }

    public Guid AreaId { get; set; }

    public StatisticsPeriodType PeriodType { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateTimeOffset UpdatedUtc { get; set; }
}
