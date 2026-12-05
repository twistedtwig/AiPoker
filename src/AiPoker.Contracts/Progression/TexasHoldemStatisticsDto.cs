namespace AiPoker.Contracts.Progression;

/// <summary>Texas Hold'em play-style statistics as percentages (0-100) or ratios. Null when there was no opportunity yet.</summary>
public sealed record TexasHoldemStatisticsDto(
    string Period,
    DateOnly PeriodStart,
    int HandsDealt,
    decimal? PercentHandsEntered,
    decimal? PercentBetPreFlop,
    decimal? PercentBetFlop,
    decimal? PercentBetTurn,
    decimal? PercentBetRiver,
    decimal? PercentChecks,
    decimal? PercentFolds,
    decimal? PercentFoldToRaisePreFlop,
    decimal? PercentFoldToRaiseFlop,
    decimal? PercentFoldToRaiseTurn,
    decimal? PercentFoldToRaiseRiver,
    decimal? PercentChasingRiver,
    decimal? PercentWonWithoutBestHand,
    decimal? ChipEfficiency,
    decimal? HandsPlayedPerHandWon,
    decimal? FlopsPlayedPerHandWon);
