using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Accounts.DeactivateAiPersona;

public sealed record DeactivateAiPersonaCommand(ActorContext Actor, Guid PersonaId) : ICommand;
