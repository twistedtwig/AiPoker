using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.StandUp;

/// <summary>
/// Leave the seat and return the stack to the account. During a hand the player is sat out and leaves when it ends.
/// </summary>
public sealed record StandUpCommand(ActorContext Actor, Guid TableId) : ICommand;
