using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Accounts.RevokePersonaTokens;

public sealed record RevokePersonaTokensCommand(ActorContext Actor, Guid PersonaId) : ICommand, ISystemAdminCommand;
