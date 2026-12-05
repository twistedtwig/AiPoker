namespace AiPoker.Games.Abstractions;

/// <summary>Game-independent facts about a finished hand, used for results, statistics and XP.</summary>
public sealed record GameHandSummary(long PotTotal, int PlayersAtStart, int PlayersAtEnd, IReadOnlyList<GameHandSeatSummary> Seats);
