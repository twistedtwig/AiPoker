namespace AiPoker.Application.Admin;

using Common;
using HoH.Architecture.CQRS.Command;

/// <summary>
/// A system administrator disables an account: it can no longer sign in or get tokens, every existing token is revoked
/// and its personas leave their tables (after the current hand when they are in one).
/// </summary>
public sealed record DisableAccountCommand(ActorContext Actor, Guid AccountId) : ICommand, ISystemAdminCommand;
