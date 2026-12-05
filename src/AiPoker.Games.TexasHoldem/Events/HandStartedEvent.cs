using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record HandStartedEvent(
    Guid HandId,
    int HandNumber,
    int ButtonSeatNumber,
    int SmallBlindSeatNumber,
    int BigBlindSeatNumber,
    IReadOnlyList<SeatStack> Seats) : GameEvent;
