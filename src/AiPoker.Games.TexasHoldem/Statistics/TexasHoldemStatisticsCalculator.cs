using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem.Statistics;

/// <summary>
/// Works out each player's statistics counters from a finished hand. The server knows every hole card and the order of
/// the deck, so "was the player behind?" and "did a folded player have the better hand?" are answered exactly.
/// </summary>
public static class TexasHoldemStatisticsCalculator
{
    public static IReadOnlyDictionary<int, TexasHoldemCounterSet> Calculate(TexasHoldemHandState state)
    {
        if (!state.IsComplete)
        {
            throw new InvalidOperationException("Statistics can only be calculated for a finished hand.");
        }

        var countersBySeat = state.Players.ToDictionary(player => player.SeatNumber, _ => new TexasHoldemCounterSet());
        var foldStreetBySeat = new Dictionary<int, Street>();
        var facedRaise = new HashSet<(int SeatNumber, Street Street)>();
        var foldedToRaise = new HashSet<(int SeatNumber, Street Street)>();
        var acted = new HashSet<(int SeatNumber, Street Street)>();
        var aggressive = new HashSet<(int SeatNumber, Street Street)>();
        var calledOnTurn = new HashSet<int>();
        var chasedRiver = new HashSet<int>();

        foreach (var record in state.ActionHistory)
        {
            if (record.IsBlind)
            {
                continue;
            }

            var counters = countersBySeat[record.SeatNumber];
            counters.ActionsTaken++;
            acted.Add((record.SeatNumber, record.Street));
            if (record.Kind == TexasHoldemActionKind.Check)
            {
                counters.Checks++;
            }

            if (record.IsAggressive)
            {
                aggressive.Add((record.SeatNumber, record.Street));
            }

            var isFacingRaise = record.Street == Street.PreFlop
                ? record.CurrentBetBefore > state.Settings.BigBlind
                : record.CurrentBetBefore > 0;
            if (isFacingRaise)
            {
                facedRaise.Add((record.SeatNumber, record.Street));
            }

            if (record.Kind == TexasHoldemActionKind.Fold)
            {
                counters.Folds++;
                if (isFacingRaise)
                {
                    foldedToRaise.Add((record.SeatNumber, record.Street));
                }
            }

            if (record.Street == Street.PreFlop && record.IsVoluntary)
            {
                counters.VoluntarilyEntered = 1;
            }

            if (record.Street == Street.Turn && record.Kind == TexasHoldemActionKind.Call && record.AmountToCallBefore > 0)
            {
                calledOnTurn.Add(record.SeatNumber);
                if (IsChase(state, record, foldStreetBySeat.Keys))
                {
                    chasedRiver.Add(record.SeatNumber);
                }
            }

            if (record.Kind == TexasHoldemActionKind.Fold)
            {
                foldStreetBySeat[record.SeatNumber] = record.Street;
            }
        }

        var playersAtEnd = state.Players.Count(player => !player.HasFolded);
        var fullBoard = FindFullBoard(state);
        foreach (var player in state.Players)
        {
            var counters = countersBySeat[player.SeatNumber];
            var seatNumber = player.SeatNumber;
            counters.HandsDealt = 1;
            counters.SawFlop = SawStreet(state, foldStreetBySeat, seatNumber, Street.Flop);
            counters.SawTurn = SawStreet(state, foldStreetBySeat, seatNumber, Street.Turn);
            counters.SawRiver = SawStreet(state, foldStreetBySeat, seatNumber, Street.River);
            counters.WentToShowdown = !player.HasFolded && playersAtEnd > 1 ? 1 : 0;
            counters.ActedPreFlop = acted.Contains((seatNumber, Street.PreFlop)) ? 1 : 0;
            counters.ActedFlop = acted.Contains((seatNumber, Street.Flop)) ? 1 : 0;
            counters.ActedTurn = acted.Contains((seatNumber, Street.Turn)) ? 1 : 0;
            counters.ActedRiver = acted.Contains((seatNumber, Street.River)) ? 1 : 0;
            counters.BetOrRaisedPreFlop = aggressive.Contains((seatNumber, Street.PreFlop)) ? 1 : 0;
            counters.BetOrRaisedFlop = aggressive.Contains((seatNumber, Street.Flop)) ? 1 : 0;
            counters.BetOrRaisedTurn = aggressive.Contains((seatNumber, Street.Turn)) ? 1 : 0;
            counters.BetOrRaisedRiver = aggressive.Contains((seatNumber, Street.River)) ? 1 : 0;
            counters.FacedRaisePreFlop = facedRaise.Contains((seatNumber, Street.PreFlop)) ? 1 : 0;
            counters.FoldedToRaisePreFlop = foldedToRaise.Contains((seatNumber, Street.PreFlop)) ? 1 : 0;
            counters.FacedRaiseFlop = facedRaise.Contains((seatNumber, Street.Flop)) ? 1 : 0;
            counters.FoldedToRaiseFlop = foldedToRaise.Contains((seatNumber, Street.Flop)) ? 1 : 0;
            counters.FacedRaiseTurn = facedRaise.Contains((seatNumber, Street.Turn)) ? 1 : 0;
            counters.FoldedToRaiseTurn = foldedToRaise.Contains((seatNumber, Street.Turn)) ? 1 : 0;
            counters.FacedRaiseRiver = facedRaise.Contains((seatNumber, Street.River)) ? 1 : 0;
            counters.FoldedToRaiseRiver = foldedToRaise.Contains((seatNumber, Street.River)) ? 1 : 0;
            counters.CalledOnTurn = calledOnTurn.Contains(seatNumber) ? 1 : 0;
            counters.ChasedRiver = chasedRiver.Contains(seatNumber) ? 1 : 0;
            counters.NetChips = player.Stack - player.StartingStack;

            if (player.Winnings > 0)
            {
                counters.HandsWon = 1;
                counters.WonWithoutShowdown = playersAtEnd == 1 ? 1 : 0;
                counters.WonWithoutBestHand = FoldedOpponentHadBetterHand(state, player, fullBoard) ? 1 : 0;
            }
        }

        return countersBySeat;
    }

    /// <summary>
    /// The five community cards the hand had or would have had: the board dealt so far, completed from the deck in the
    /// order the dealer would have used (burn, then deal).
    /// </summary>
    public static IReadOnlyList<Card> FindFullBoard(TexasHoldemHandState state)
    {
        var board = state.CommunityCards.ToList();
        var position = state.DeckPosition;
        while (board.Count < 5 && position < state.Deck.Count)
        {
            position++;
            var cardCount = board.Count == 0 ? 3 : 1;
            for (var index = 0; index < cardCount && position < state.Deck.Count; index++)
            {
                board.Add(state.Deck[position]);
                position++;
            }
        }

        return board;
    }

    private static int SawStreet(TexasHoldemHandState state, Dictionary<int, Street> foldStreetBySeat, int seatNumber, Street street)
    {
        var communityCardsNeeded = street switch
        {
            Street.Flop => 3,
            Street.Turn => 4,
            _ => 5,
        };
        if (state.CommunityCards.Count < communityCardsNeeded)
        {
            return 0;
        }

        return !foldStreetBySeat.TryGetValue(seatNumber, out var foldStreet) || foldStreet >= street ? 1 : 0;
    }

    /// <summary>
    /// A turn call is a chase when the caller is behind an opponent still in the hand and the chance of winning on the
    /// river is below the share of the final pot the call costs.
    /// </summary>
    private static bool IsChase(TexasHoldemHandState state, TexasHoldemActionRecord record, IEnumerable<int> foldedSeatNumbers)
    {
        if (state.CommunityCards.Count < 4)
        {
            return false;
        }

        var folded = foldedSeatNumbers.ToHashSet();
        var caller = state.GetPlayer(record.SeatNumber);
        var opponents = state.Players
            .Where(player => player.SeatNumber != record.SeatNumber && !folded.Contains(player.SeatNumber))
            .ToList();
        if (opponents.Count == 0)
        {
            return false;
        }

        var turnBoard = state.CommunityCards.Take(4).ToList();
        var callerNow = HandEvaluator.Evaluate([.. caller.HoleCards, .. turnBoard]).Score;
        var bestOpponentNow = opponents.Max(opponent => HandEvaluator.Evaluate([.. opponent.HoleCards, .. turnBoard]).Score);
        if (callerNow >= bestOpponentNow)
        {
            return false;
        }

        var knownCards = turnBoard
            .Concat(caller.HoleCards)
            .Concat(opponents.SelectMany(opponent => opponent.HoleCards))
            .ToHashSet();
        var riverCards = Deck.CreateStandard().Where(card => !knownCards.Contains(card)).ToList();
        var equity = 0.0;
        foreach (var river in riverCards)
        {
            var board = turnBoard.Append(river).ToList();
            var callerScore = HandEvaluator.Evaluate([.. caller.HoleCards, .. board]).Score;
            var opponentScores = opponents.Select(opponent => HandEvaluator.Evaluate([.. opponent.HoleCards, .. board]).Score).ToList();
            var bestOpponent = opponentScores.Max();
            if (callerScore > bestOpponent)
            {
                equity += 1;
            }
            else if (callerScore == bestOpponent)
            {
                equity += 1.0 / (opponentScores.Count(score => score == callerScore) + 1);
            }
        }

        equity /= riverCards.Count;
        var callAmount = record.AmountToCallBefore;
        var potOdds = (double)callAmount / (record.PotBefore + callAmount);
        return equity < potOdds;
    }

    private static bool FoldedOpponentHadBetterHand(TexasHoldemHandState state, HandPlayerState winner, IReadOnlyList<Card> fullBoard)
    {
        if (fullBoard.Count < 5)
        {
            return false;
        }

        var winnerScore = HandEvaluator.Evaluate([.. winner.HoleCards, .. fullBoard]).Score;
        return state.Players
            .Where(player => player.HasFolded && player.HoleCards.Count == 2)
            .Any(player => HandEvaluator.Evaluate([.. player.HoleCards, .. fullBoard]).Score > winnerScore);
    }
}
