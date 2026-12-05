using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Statistics.RebuildPersonaStatistics;

/// <summary>
/// System command: recalculates everything derived for a persona — game facts, all-time totals, period rows and XP —
/// from the raw hands and awards using the current rules. Used after a statistic's definition or the XP rules change.
/// </summary>
public sealed record RebuildPersonaStatisticsCommand(ActorContext Actor, Guid PersonaId) : ICommand;
