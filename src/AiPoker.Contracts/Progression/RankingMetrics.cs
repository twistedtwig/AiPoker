namespace AiPoker.Contracts.Progression;

public static class RankingMetrics
{
    public const string Xp = "Xp";
    public const string PercentHandsWon = "PercentHandsWon";
    public const string LargestPot = "LargestPot";
    public const string MostWon = "MostWon";

    public static readonly IReadOnlyList<string> All = [Xp, PercentHandsWon, LargestPot, MostWon];
}
