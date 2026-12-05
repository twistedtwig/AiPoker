namespace AiPoker.Contracts.Realtime;

public sealed record SeatChangedPayload(int SeatNumber, Guid? PersonaId, string? PersonaName, bool IsAi, long Stack, string Status);
