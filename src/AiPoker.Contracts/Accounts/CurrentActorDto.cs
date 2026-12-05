namespace AiPoker.Contracts.Accounts;

public sealed record CurrentActorDto(Guid AccountId, Guid PersonaId, string PersonaName, string ActorType, bool IsSystemAdmin = false);
