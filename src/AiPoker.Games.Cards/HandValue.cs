namespace AiPoker.Games.Cards;

/// <summary>
/// The strength of a five card poker hand. <see cref="Score"/> orders hands: higher wins, equal ties.
/// </summary>
public sealed record HandValue(HandCategory Category, IReadOnlyList<Rank> TieBreakRanks, IReadOnlyList<Card> BestCards) : IComparable<HandValue>
{
    public int Score
    {
        get
        {
            var score = (int)Category;
            for (var index = 0; index < 5; index++)
            {
                score = (score << 4) | (index < TieBreakRanks.Count ? (int)TieBreakRanks[index] : 0);
            }

            return score;
        }
    }

    public string Description => Category switch
    {
        HandCategory.StraightFlush when TieBreakRanks[0] == Rank.Ace => "Royal flush",
        HandCategory.StraightFlush => $"Straight flush, {RankName(TieBreakRanks[0])} high",
        HandCategory.FourOfAKind => $"Four of a kind, {PluralRankName(TieBreakRanks[0])}",
        HandCategory.FullHouse => $"Full house, {PluralRankName(TieBreakRanks[0])} full of {PluralRankName(TieBreakRanks[1])}",
        HandCategory.Flush => $"Flush, {RankName(TieBreakRanks[0])} high",
        HandCategory.Straight => $"Straight, {RankName(TieBreakRanks[0])} high",
        HandCategory.ThreeOfAKind => $"Three of a kind, {PluralRankName(TieBreakRanks[0])}",
        HandCategory.TwoPair => $"Two pair, {PluralRankName(TieBreakRanks[0])} and {PluralRankName(TieBreakRanks[1])}",
        HandCategory.OnePair => $"Pair of {PluralRankName(TieBreakRanks[0])}",
        _ => $"High card {RankName(TieBreakRanks[0])}",
    };

    public int CompareTo(HandValue? other)
    {
        return other is null ? 1 : Score.CompareTo(other.Score);
    }

    private static string RankName(Rank rank)
    {
        return rank.ToString();
    }

    private static string PluralRankName(Rank rank)
    {
        return rank == Rank.Six ? "Sixes" : $"{rank}s";
    }
}
