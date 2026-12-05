using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record PlayerToActEvent(int SeatNumber, ActionOptions Options) : GameEvent;
