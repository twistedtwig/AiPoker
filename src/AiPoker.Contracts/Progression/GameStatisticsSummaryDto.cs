namespace AiPoker.Contracts.Progression;

public sealed record GameStatisticsSummaryDto(
    Guid GameTypeId,
    string GameTypeName,
    int HandsPlayed,
    int HandsWon,
    int HandsLost,
    decimal PercentHandsWon,
    decimal AveragePotSize,
    decimal AverageWinValue,
    decimal AveragePlayersAtStart,
    decimal AveragePlayersAtEnd,
    long NetCredits,
    long LargestPotWon);
