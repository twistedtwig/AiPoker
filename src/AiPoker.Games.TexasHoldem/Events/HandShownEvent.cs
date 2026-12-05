using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record HandShownEvent(int SeatNumber, IReadOnlyList<Card> Cards, HandCategory Category, string Description) : GameEvent;
