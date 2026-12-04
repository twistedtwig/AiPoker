using AiPoker.Games.Abstractions;

namespace AiPoker.SampleBot;

/// <summary>
/// A deliberately simple starting point: raise strong starting hands, call reasonable ones, otherwise check or fold.
/// Replace this with your own AI.
/// </summary>
public static class SimpleStrategy
{
    private const string Ranks = "23456789TJQKA";

    public static PlayerActionType ChooseAction(IReadOnlyList<string> holeCards, IReadOnlyList<string> communityCards, IReadOnlyList<PlayerActionType> allowed)
    {
        var strength = ScoreHand(holeCards, communityCards);
        if (strength >= 2 && TryPick(allowed, out var aggressive, PlayerActionType.Raise, PlayerActionType.Bet))
        {
            return aggressive;
        }

        if (strength >= 1 && TryPick(allowed, out var passive, PlayerActionType.Check, PlayerActionType.Call))
        {
            return passive;
        }

        return allowed.Contains(PlayerActionType.Check) ? PlayerActionType.Check : PlayerActionType.Fold;
    }

    /// <summary>0 = weak, 1 = playable, 2 = strong.</summary>
    public static int ScoreHand(IReadOnlyList<string> holeCards, IReadOnlyList<string> communityCards)
    {
        if (holeCards.Count != 2)
        {
            return 0;
        }

        var holeRanks = holeCards.Select(card => Ranks.IndexOf(card[0])).ToArray();
        var boardRanks = communityCards.Select(card => Ranks.IndexOf(card[0])).ToHashSet();
        var isPocketPair = holeRanks[0] == holeRanks[1];
        var pairsBoard = holeRanks.Any(boardRanks.Contains);
        var highCards = holeRanks.Count(rank => rank >= Ranks.IndexOf('T'));

        if ((isPocketPair && holeRanks[0] >= Ranks.IndexOf('9')) || (pairsBoard && holeRanks.Max() >= Ranks.IndexOf('J')))
        {
            return 2;
        }

        if (isPocketPair || pairsBoard || highCards == 2 || (communityCards.Count == 0 && highCards == 1))
        {
            return 1;
        }

        return 0;
    }

    private static bool TryPick(IReadOnlyList<PlayerActionType> allowed, out PlayerActionType picked, params PlayerActionType[] preferences)
    {
        foreach (var preference in preferences)
        {
            if (allowed.Contains(preference))
            {
                picked = preference;
                return true;
            }
        }

        picked = default;
        return false;
    }
}
