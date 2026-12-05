using AiPoker.Application.Common;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.MakePlayerAction;

/// <summary>The persona to act folds, checks, calls, bets or raises.</summary>
public sealed record MakePlayerActionCommand(ActorContext Actor, Guid TableId, PlayerActionType ActionType, long Amount) : ICommand;
