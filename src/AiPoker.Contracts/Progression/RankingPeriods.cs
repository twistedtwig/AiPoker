namespace AiPoker.Contracts.Progression;

public static class RankingPeriods
{
    public const string AllTime = "AllTime";
    public const string Year = "Year";
    public const string Month = "Month";
    public const string Week = "Week";
    public const string Day = "Day";

    public static readonly IReadOnlyList<string> All = [AllTime, Year, Month, Week, Day];
}
