using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Accounts.GetPersona;

public sealed record GetPersonaQuery(Guid PersonaId) : IQuery;
