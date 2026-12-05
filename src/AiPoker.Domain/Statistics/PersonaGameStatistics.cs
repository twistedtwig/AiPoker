namespace AiPoker.Domain.Statistics;

/// <summary>
/// All-time hand outcomes for a persona in one game type and area. Updated as each hand is processed, so it is close to
/// real time; the period tables are rolled up a little later.
/// </summary>
public class PersonaGameStatistics : HandOutcomeCounters, IPersonaStatisticsRow
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public Guid GameTypeId { get; set; }

    public Guid AreaId { get; set; }

    public DateTimeOffset LastHandUtc { get; set; }
}
