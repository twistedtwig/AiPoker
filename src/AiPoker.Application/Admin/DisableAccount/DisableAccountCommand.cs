using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Admin.DisableAccount;

/// <summary>
/// A system administrator disables an account: it can no longer sign in or get tokens, every existing token is revoked
/// and its personas leave their tables (after the current hand when they are in one).
/// </summary>
public sealed record DisableAccountCommand(ActorContext Actor, Guid AccountId) : ICommand, ISystemAdminCommand;
