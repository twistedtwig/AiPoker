namespace AiPoker.Games.TexasHoldem.Events;

public sealed record SeatStack(int SeatNumber, Guid PersonaId, long Stack);
