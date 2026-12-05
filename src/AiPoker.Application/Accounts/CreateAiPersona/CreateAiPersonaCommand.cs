using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Accounts.CreateAiPersona;

public sealed record CreateAiPersonaCommand(ActorContext Actor, Guid PersonaId, string Name) : ICommand;
