using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record HandCompletedEvent(Guid HandId, IReadOnlyList<SeatStack> FinalStacks) : GameEvent;
