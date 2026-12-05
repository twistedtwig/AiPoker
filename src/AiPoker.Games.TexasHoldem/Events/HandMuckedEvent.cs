using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record HandMuckedEvent(int SeatNumber) : GameEvent;
