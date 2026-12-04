namespace AiPoker.Games.Cards;

public static class HandEvaluator
{
    /// <summary>Finds the best five card hand from five to seven cards.</summary>
    public static HandValue Evaluate(IReadOnlyList<Card> cards)
    {
        if (cards.Count is < 5 or > 7)
        {
            throw new ArgumentException("Between five and seven cards are required.", nameof(cards));
        }

        if (cards.Distinct().Count() != cards.Count)
        {
            throw new ArgumentException("Cards must be unique.", nameof(cards));
        }

        HandValue? best = null;
        foreach (var combination in FindFiveCardCombinations(cards))
        {
            var value = EvaluateFiveCards(combination);
            if (best is null || value.Score > best.Score)
            {
                best = value;
            }
        }

        return best!;
    }

    private static IEnumerable<Card[]> FindFiveCardCombinations(IReadOnlyList<Card> cards)
    {
        var count = cards.Count;
        for (var first = 0; first < count - 4; first++)
        {
            for (var second = first + 1; second < count - 3; second++)
            {
                for (var third = second + 1; third < count - 2; third++)
                {
                    for (var fourth = third + 1; fourth < count - 1; fourth++)
                    {
                        for (var fifth = fourth + 1; fifth < count; fifth++)
                        {
                            yield return [cards[first], cards[second], cards[third], cards[fourth], cards[fifth]];
                        }
                    }
                }
            }
        }
    }

    private static HandValue EvaluateFiveCards(Card[] cards)
    {
        var ordered = cards.OrderByDescending(card => card.Rank).ToArray();
        var isFlush = ordered.All(card => card.Suit == ordered[0].Suit);
        var straightHighRank = FindStraightHighRank(ordered);

        if (isFlush && straightHighRank is not null)
        {
            return new HandValue(HandCategory.StraightFlush, [straightHighRank.Value], OrderStraight(ordered, straightHighRank.Value));
        }

        var groups = ordered
            .GroupBy(card => card.Rank)
            .OrderByDescending(group => group.Count())
            .ThenByDescending(group => group.Key)
            .ToArray();
        var groupRanks = groups.Select(group => group.Key).ToArray();
        var groupedCards = groups.SelectMany(group => group).ToArray();

        if (groups[0].Count() == 4)
        {
            return new HandValue(HandCategory.FourOfAKind, groupRanks, groupedCards);
        }

        if (groups[0].Count() == 3 && groups[1].Count() == 2)
        {
            return new HandValue(HandCategory.FullHouse, groupRanks, groupedCards);
        }

        if (isFlush)
        {
            return new HandValue(HandCategory.Flush, ordered.Select(card => card.Rank).ToArray(), ordered);
        }

        if (straightHighRank is not null)
        {
            return new HandValue(HandCategory.Straight, [straightHighRank.Value], OrderStraight(ordered, straightHighRank.Value));
        }

        if (groups[0].Count() == 3)
        {
            return new HandValue(HandCategory.ThreeOfAKind, groupRanks, groupedCards);
        }

        if (groups[0].Count() == 2 && groups[1].Count() == 2)
        {
            return new HandValue(HandCategory.TwoPair, groupRanks, groupedCards);
        }

        if (groups[0].Count() == 2)
        {
            return new HandValue(HandCategory.OnePair, groupRanks, groupedCards);
        }

        return new HandValue(HandCategory.HighCard, ordered.Select(card => card.Rank).ToArray(), ordered);
    }

    private static Rank? FindStraightHighRank(Card[] orderedDescending)
    {
        var ranks = orderedDescending.Select(card => (int)card.Rank).Distinct().ToArray();
        if (ranks.Length != 5)
        {
            return null;
        }

        if (ranks[0] - ranks[4] == 4)
        {
            return (Rank)ranks[0];
        }

        var isWheel = ranks[0] == (int)Rank.Ace && ranks[1] == (int)Rank.Five && ranks[4] == (int)Rank.Two;
        return isWheel ? Rank.Five : null;
    }

    private static Card[] OrderStraight(Card[] orderedDescending, Rank highRank)
    {
        if (highRank == Rank.Five && orderedDescending[0].Rank == Rank.Ace)
        {
            return [.. orderedDescending.Skip(1), orderedDescending[0]];
        }

        return orderedDescending;
    }
}
