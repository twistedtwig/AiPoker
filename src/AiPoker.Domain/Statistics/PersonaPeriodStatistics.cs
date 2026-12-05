using AiPoker.Games.Abstractions.Statistics;

namespace AiPoker.Domain.Statistics;

/// <summary>Hand outcomes for a persona, game type and area in one day, week, month, year or all time.</summary>
public class PersonaPeriodStatistics : HandOutcomeCounters, IPeriodStatisticsRow, IPersonaStatisticsRow
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public Guid GameTypeId { get; set; }

    public Guid AreaId { get; set; }

    public StatisticsPeriodType PeriodType { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateTimeOffset UpdatedUtc { get; set; }
}
