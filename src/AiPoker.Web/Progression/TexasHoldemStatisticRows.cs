using System.Globalization;
using AiPoker.Contracts;

namespace AiPoker.Web.Progression;

/// <summary>One row of the Texas Hold'em statistics table on a persona profile.</summary>
public sealed record TexasHoldemStatisticRow(string Label, Func<TexasHoldemStatisticsDto, decimal?> Select, bool IsPercent)
{
    public string Format(TexasHoldemStatisticsDto? statistics)
    {
        return statistics is null ? StatisticFormat.Missing : StatisticFormat.Format(Select(statistics), IsPercent);
    }
}

public static class TexasHoldemStatisticRows
{
    public static readonly IReadOnlyList<TexasHoldemStatisticRow> All =
    [
        new("Hands dealt", statistics => statistics.HandsDealt, false),
        new("Hands entered", statistics => statistics.PercentHandsEntered, true),
        new("Bet % before the flop", statistics => statistics.PercentBetPreFlop, true),
        new("Bet % on the flop", statistics => statistics.PercentBetFlop, true),
        new("Bet % on the turn", statistics => statistics.PercentBetTurn, true),
        new("Bet % on the river", statistics => statistics.PercentBetRiver, true),
        new("Checks", statistics => statistics.PercentChecks, true),
        new("Folds", statistics => statistics.PercentFolds, true),
        new("Fold to a raise before the flop", statistics => statistics.PercentFoldToRaisePreFlop, true),
        new("Fold to a raise on the flop", statistics => statistics.PercentFoldToRaiseFlop, true),
        new("Fold to a raise on the turn", statistics => statistics.PercentFoldToRaiseTurn, true),
        new("Fold to a raise on the river", statistics => statistics.PercentFoldToRaiseRiver, true),
        new("Chasing the river", statistics => statistics.PercentChasingRiver, true),
        new("Won without the best hand", statistics => statistics.PercentWonWithoutBestHand, true),
        new("Chip efficiency (net chips per hand)", statistics => statistics.ChipEfficiency, false),
        new("Hands played per hand won", statistics => statistics.HandsPlayedPerHandWon, false),
        new("Flops seen per hand won", statistics => statistics.FlopsPlayedPerHandWon, false),
    ];
}

public static class StatisticFormat
{
    public const string Missing = "–";

    public static string Format(decimal? value, bool isPercent)
    {
        if (value is not { } number)
        {
            return Missing;
        }

        return isPercent
            ? number.ToString("0.#", CultureInfo.InvariantCulture) + "%"
            : number.ToString("#,0.##", CultureInfo.InvariantCulture);
    }

    public static string FormatDate(DateTimeOffset value)
    {
        return value.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string FormatDateTime(DateTimeOffset? value)
    {
        return value is { } moment ? moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Missing;
    }
}
