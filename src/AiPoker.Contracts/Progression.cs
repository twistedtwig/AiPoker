namespace AiPoker.Contracts;

public static class RankingMetrics
{
    public const string Xp = "Xp";
    public const string PercentHandsWon = "PercentHandsWon";
    public const string LargestPot = "LargestPot";
    public const string MostWon = "MostWon";

    public static readonly IReadOnlyList<string> All = [Xp, PercentHandsWon, LargestPot, MostWon];
}

public static class RankingPeriods
{
    public const string AllTime = "AllTime";
    public const string Year = "Year";
    public const string Month = "Month";
    public const string Week = "Week";
    public const string Day = "Day";

    public static readonly IReadOnlyList<string> All = [AllTime, Year, Month, Week, Day];
}

/// <param name="Value">The ranked number: current XP, % of hands won, largest pot won or net credits won.</param>
public sealed record RankingDto(
    int Position,
    Guid PersonaId,
    string PersonaName,
    bool IsAi,
    int Level,
    decimal Value,
    int HandsPlayed,
    int HandsWon,
    long NetCredits,
    long LargestPotWon);

public sealed record RankingListDto(
    string Metric,
    string Period,
    DateOnly? PeriodStart,
    Guid? GameTypeId,
    Guid? AreaId,
    int MinimumHands,
    IReadOnlyList<RankingDto> Items);

public sealed record AreaDto(Guid AreaId, string Name, string Type, bool EarnsXp);

public sealed record BadgeAwardDto(Guid BadgeId, string Name, string Description, DateTimeOffset AwardedUtc);

/// <summary>XP details are only included when viewing one of your own personas.</summary>
public sealed record PersonaXpDto(decimal CurrentXp, decimal AllTimeXp, decimal XpIntoLevel, int XpForNextLevel, decimal PercentToNextLevel);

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

public sealed record PersonaProfileDto(
    Guid PersonaId,
    string Name,
    bool IsAi,
    int Level,
    DateTimeOffset CreatedUtc,
    bool IsMine,
    PersonaXpDto? Xp,
    IReadOnlyList<BadgeAwardDto> Badges,
    IReadOnlyList<GameStatisticsSummaryDto> Games,
    IReadOnlyList<TexasHoldemStatisticsDto>? TexasHoldem);
