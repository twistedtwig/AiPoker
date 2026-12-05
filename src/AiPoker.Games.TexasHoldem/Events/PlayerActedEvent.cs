using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record PlayerActedEvent(
    int SeatNumber,
    PlayerActionType ActionType,
    long AmountAdded,
    long StreetContribution,
    long Stack,
    bool IsAllIn,
    bool WasTimeout,
    long PotTotal) : GameEvent;
