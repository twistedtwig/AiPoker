namespace AiPoker.Application.Accounts.GetPersona;

public sealed record PersonaSummary(Guid PersonaId, Guid AccountId, string Name, Domain.PersonaType Type, bool IsActive);
