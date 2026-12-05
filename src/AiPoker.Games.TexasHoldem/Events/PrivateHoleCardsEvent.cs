using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Events;

/// <summary>Private: only sent to the seat that owns the cards.</summary>
public sealed record PrivateHoleCardsEvent(int SeatNumber, IReadOnlyList<Card> Cards) : GameEvent;
