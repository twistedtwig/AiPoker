using AiPoker.Domain;

namespace AiPoker.Application.Statistics;

/// <summary>
/// Game-specific statistics. Each game type keeps its own fact and period tables; the generic outcome statistics
/// (hands won, pot sizes...) are handled for every game by <see cref="HandOutcomeStatistics"/>.
/// </summary>
public interface IGameStatisticsModule
{
    bool Handles(Guid gameTypeId);

    /// <summary>Adds (without saving) the per-persona facts for a finished hand.</summary>
    Task RecordHandAsync(Hand hand, IReadOnlyList<HandResult> results, CancellationToken cancellationToken);

    /// <summary>Rolls the persona's facts that are not yet included into day, week, month, year and all-time rows.</summary>
    Task RollUpAsync(Guid personaId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Recalculates the persona's facts from stored hands and deletes their period rows, ready for a fresh roll-up.</summary>
    Task ResetAsync(Guid personaId, CancellationToken cancellationToken);
}
