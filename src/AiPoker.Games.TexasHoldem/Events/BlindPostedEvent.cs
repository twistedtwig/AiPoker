using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record BlindPostedEvent(int SeatNumber, BlindType BlindType, long Amount, long Stack, bool IsAllIn) : GameEvent;
