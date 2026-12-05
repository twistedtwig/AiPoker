using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Statistics.RollUpPersonaStatistics;

/// <summary>System command: rolls a persona's new hands into their day, week, month, year and all-time statistics.</summary>
public sealed record RollUpPersonaStatisticsCommand(ActorContext Actor, Guid PersonaId) : ICommand;
