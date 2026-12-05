namespace AiPoker.Games.Abstractions;

public sealed record GameSeatSnapshot(int SeatNumber, Guid PersonaId, long StartingStack, long Stack, bool HasFolded, bool IsAllIn);
