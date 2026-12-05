using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.JoinTable;

/// <summary>Become an observer of a table, which allows seeing its seats and public events.</summary>
public sealed record JoinTableCommand(ActorContext Actor, Guid TableId) : ICommand;
