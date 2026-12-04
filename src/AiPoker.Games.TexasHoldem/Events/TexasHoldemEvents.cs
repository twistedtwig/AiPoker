using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Events;

public enum BlindType
{
    SmallBlind = 0,
    BigBlind = 1,
    EntryBlind = 2,
}

public sealed record SeatStack(int SeatNumber, Guid PersonaId, long Stack);

public sealed record PotShare(int SeatNumber, long Amount);

public sealed record HandStartedEvent(
    Guid HandId,
    int HandNumber,
    int ButtonSeatNumber,
    int SmallBlindSeatNumber,
    int BigBlindSeatNumber,
    IReadOnlyList<SeatStack> Seats) : GameEvent;

public sealed record BlindPostedEvent(int SeatNumber, BlindType BlindType, long Amount, long Stack, bool IsAllIn) : GameEvent;

/// <summary>Public: everyone learns who was dealt how many face-down cards, never which ones.</summary>
public sealed record HoleCardsDealtEvent(IReadOnlyList<int> SeatNumbers, int CardsPerPlayer) : GameEvent;

/// <summary>Private: only sent to the seat that owns the cards.</summary>
public sealed record PrivateHoleCardsEvent(int SeatNumber, IReadOnlyList<Card> Cards) : GameEvent;

public sealed record PlayerToActEvent(int SeatNumber, ActionOptions Options) : GameEvent;

public sealed record PlayerActedEvent(
    int SeatNumber,
    PlayerActionType ActionType,
    long AmountAdded,
    long StreetContribution,
    long Stack,
    bool IsAllIn,
    bool WasTimeout,
    long PotTotal) : GameEvent;

public sealed record CommunityCardsDealtEvent(Street Street, IReadOnlyList<Card> Cards, IReadOnlyList<Card> Board) : GameEvent;

public sealed record UncalledBetReturnedEvent(int SeatNumber, long Amount) : GameEvent;

public sealed record HandShownEvent(int SeatNumber, IReadOnlyList<Card> Cards, HandCategory Category, string Description) : GameEvent;

public sealed record HandMuckedEvent(int SeatNumber) : GameEvent;

public sealed record PotAwardedEvent(int PotIndex, long Amount, IReadOnlyList<PotShare> Winners, string? WinningHandDescription) : GameEvent;

public sealed record HandCompletedEvent(Guid HandId, IReadOnlyList<SeatStack> FinalStacks) : GameEvent;
