using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record CommunityCardsDealtEvent(Street Street, IReadOnlyList<Card> Cards, IReadOnlyList<Card> Board) : GameEvent;
