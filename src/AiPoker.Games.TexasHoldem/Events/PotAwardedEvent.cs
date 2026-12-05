using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem.Events;

public sealed record PotAwardedEvent(int PotIndex, long Amount, IReadOnlyList<PotShare> Winners, string? WinningHandDescription) : GameEvent;
