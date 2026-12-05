namespace AiPoker.Domain.Statistics;

/// <summary>Rows of hand outcome statistics that belong to a persona, game type and area.</summary>
public interface IPersonaStatisticsRow
{
    Guid PersonaId { get; }

    Guid GameTypeId { get; }

    Guid AreaId { get; }
}
