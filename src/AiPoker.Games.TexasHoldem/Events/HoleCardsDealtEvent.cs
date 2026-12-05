using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

/// <summary>Public: everyone learns who was dealt how many face-down cards, never which ones.</summary>
public sealed record HoleCardsDealtEvent(IReadOnlyList<int> SeatNumbers, int CardsPerPlayer) : GameEvent;
