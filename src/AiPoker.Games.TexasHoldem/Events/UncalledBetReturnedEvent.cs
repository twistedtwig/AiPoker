using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record UncalledBetReturnedEvent(int SeatNumber, long Amount) : GameEvent;
