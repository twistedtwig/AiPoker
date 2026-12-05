namespace AiPoker.Games.Abstractions;

public sealed record GameSeat(int SeatNumber, Guid PersonaId, long Stack, bool MustPostEntryBlind);
