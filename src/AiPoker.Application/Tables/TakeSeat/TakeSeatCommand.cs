using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.TakeSeat;

public sealed record TakeSeatCommand(ActorContext Actor, Guid TableId, int SeatNumber) : ICommand;
