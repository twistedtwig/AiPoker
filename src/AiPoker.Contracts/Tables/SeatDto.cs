namespace AiPoker.Contracts.Tables;

public sealed record SeatDto(
    Guid SeatId,
    int SeatNumber,
    bool IsFree,
    Guid? PersonaId,
    string? PersonaName,
    bool IsAi,
    long Stack,
    string Status,
    int? Level = null);
