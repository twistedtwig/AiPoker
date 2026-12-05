using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Accounts.RevokeAccountTokens;

/// <summary>Admin action: every token issued to the account (website and all its AI personas) stops working.</summary>
public sealed record RevokeAccountTokensCommand(ActorContext Actor, Guid AccountId) : ICommand, ISystemAdminCommand;
