namespace AiPoker.Contracts.Admin;

public sealed record SeatAdminDto(Guid TableId, string TableName, int SeatNumber, Guid PersonaId, long Stack, string Status);
