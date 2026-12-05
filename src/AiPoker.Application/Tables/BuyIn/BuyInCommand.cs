using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.BuyIn;

/// <summary>Move credits from the account onto the table in front of the persona's seat.</summary>
public sealed record BuyInCommand(ActorContext Actor, Guid TableId, long Amount) : ICommand;
