namespace AiPoker.Contracts.Admin;

public sealed record PersonaAdminDto(Guid PersonaId, string Name, string Type, bool IsActive, int Level, decimal CurrentXp, decimal AllTimeXp, DateTimeOffset CreatedUtc);
