namespace AiPoker.Application.Admin;

using Common;
using HoH.Architecture.CQRS.Command;

public sealed record EnableAccountCommand(ActorContext Actor, Guid AccountId) : ICommand, ISystemAdminCommand;
