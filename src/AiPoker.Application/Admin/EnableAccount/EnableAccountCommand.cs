using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Admin.EnableAccount;

public sealed record EnableAccountCommand(ActorContext Actor, Guid AccountId) : ICommand, ISystemAdminCommand;
