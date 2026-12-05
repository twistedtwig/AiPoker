using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem;

public sealed record TexasHoldemStartResult(bool Success, string? Error, TexasHoldemHandState? State, IReadOnlyList<GameEvent> Events);
