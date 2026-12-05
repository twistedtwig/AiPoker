using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Statistics.CalculateHandStatistics;

/// <summary>
/// System command, run by a job for each finished hand: adds it to the all-time totals, records game-specific facts,
/// awards hand-win XP and asks for each player's period statistics to be rolled up shortly. Safe to run twice.
/// </summary>
public sealed record CalculateHandStatisticsCommand(ActorContext Actor, Guid HandId) : ICommand;
