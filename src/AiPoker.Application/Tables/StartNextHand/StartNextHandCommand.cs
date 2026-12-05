using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.StartNextHand;

/// <summary>System command: deal the next hand at a table whose start time has arrived.</summary>
public sealed record StartNextHandCommand(ActorContext Actor, Guid TableId) : ICommand;
