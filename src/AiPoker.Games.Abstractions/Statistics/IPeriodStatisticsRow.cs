namespace AiPoker.Games.Abstractions.Statistics;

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
