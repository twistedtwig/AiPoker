namespace AiPoker.Contracts.Accounts;

public sealed record PersonaDto(Guid PersonaId, string Name, string Type, bool IsActive, DateTimeOffset CreatedUtc, int Level = 1);
