using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.ApplyTimeout;

/// <summary>
/// System command: the player to act ran out of time. They check if they can, otherwise fold, and are sat out of
/// later hands so an absent player does not hold the table up.
/// </summary>
public sealed record ApplyTimeoutCommand(ActorContext Actor, Guid TableId) : ICommand;
