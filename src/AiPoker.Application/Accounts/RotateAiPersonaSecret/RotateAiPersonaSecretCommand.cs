using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Accounts.RotateAiPersonaSecret;

public sealed record RotateAiPersonaSecretCommand(ActorContext Actor, Guid PersonaId) : ICommand;
