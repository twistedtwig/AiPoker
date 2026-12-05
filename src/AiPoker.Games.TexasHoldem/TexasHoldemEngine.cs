using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.Betting;
using AiPoker.Games.TexasHoldem.Events;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem;

/// <summary>
/// Pure Texas Hold'em rules. Methods mutate the state passed in and return the events produced; on failure the state is
/// left untouched. Uses a moving button: it always advances to the next player dealt into the hand.
/// </summary>
public sealed class TexasHoldemEngine
{
    private const int HoleCardCount = 2;

    private readonly IShuffler _shuffler;

    public TexasHoldemEngine(IShuffler shuffler)
    {
        _shuffler = shuffler;
    }

    public TexasHoldemStartResult StartHand(
        TexasHoldemSettings settings,
        Guid handId,
        int handNumber,
        IReadOnlyList<GameSeat> seats,
        int? previousButtonSeatNumber)
    {
        var settingsErrors = settings.Validate();
        if (settingsErrors.Count > 0)
        {
            return new TexasHoldemStartResult(false, string.Join(" ", settingsErrors), null, []);
        }

        if (seats.Select(seat => seat.SeatNumber).Distinct().Count() != seats.Count)
        {
            return new TexasHoldemStartResult(false, "Seat numbers must be unique.", null, []);
        }

        var dealtSeats = seats.Where(seat => seat.Stack > 0).OrderBy(seat => seat.SeatNumber).ToList();
        if (dealtSeats.Count < 2)
        {
            return new TexasHoldemStartResult(false, "At least two players with chips are needed to start a hand.", null, []);
        }

        var state = new TexasHoldemHandState
        {
            HandId = handId,
            HandNumber = handNumber,
            Settings = settings,
            Deck = Deck.CreateShuffled(_shuffler).ToList(),
            Street = Street.PreFlop,
            Players = dealtSeats
                .Select(seat => new HandPlayerState
                {
                    SeatNumber = seat.SeatNumber,
                    PersonaId = seat.PersonaId,
                    StartingStack = seat.Stack,
                    Stack = seat.Stack,
                })
                .ToList(),
        };

        AssignButtonAndBlinds(state, previousButtonSeatNumber);

        var events = new List<GameEvent>
        {
            new HandStartedEvent(
                handId,
                handNumber,
                state.ButtonSeatNumber,
                state.SmallBlindSeatNumber,
                state.BigBlindSeatNumber,
                state.Players.Select(player => new SeatStack(player.SeatNumber, player.PersonaId, player.Stack)).ToList()),
        };

        PostBlind(state, events, state.SmallBlindSeatNumber, settings.SmallBlind, BlindType.SmallBlind);
        PostBlind(state, events, state.BigBlindSeatNumber, settings.BigBlind, BlindType.BigBlind);
        PostEntryBlinds(state, events, seats);

        state.CurrentBet = settings.BigBlind;
        state.FullRaiseLevel = settings.BigBlind;
        state.LastFullRaiseSize = settings.BigBlind;
        state.BetsThisStreet = 1;

        DealHoleCards(state, events);
        AdvanceAction(state, events, state.BigBlindSeatNumber);

        return new TexasHoldemStartResult(true, null, state, events);
    }

    public ActionOptions? GetActionOptions(TexasHoldemHandState state)
    {
        if (state.IsComplete || state.SeatToActNumber is null)
        {
            return null;
        }

        return BuildActionOptions(state, state.GetPlayer(state.SeatToActNumber.Value));
    }

    public TexasHoldemStepResult ApplyAction(TexasHoldemHandState state, PlayerAction action)
    {
        return ApplyActionInternal(state, action, wasTimeout: false);
    }

    /// <summary>Checks when checking is free, otherwise folds.</summary>
    public TexasHoldemStepResult ApplyTimeout(TexasHoldemHandState state)
    {
        var options = GetActionOptions(state);
        if (options is null)
        {
            return TexasHoldemStepResult.Failure("No player is waiting to act.");
        }

        var actionType = options.Allows(PlayerActionType.Check) ? PlayerActionType.Check : PlayerActionType.Fold;
        return ApplyActionInternal(state, new PlayerAction(options.SeatNumber, actionType), wasTimeout: true);
    }

    public TexasHoldemHandView GetView(TexasHoldemHandState state, int? viewerSeatNumber)
    {
        var players = state.Players
            .OrderBy(player => player.SeatNumber)
            .Select(player =>
            {
                var canSeeCards = player.HasShownCards || (viewerSeatNumber == player.SeatNumber && !player.HasFolded);
                var cardCount = player.HasFolded ? 0 : player.HoleCards.Count;
                return new TexasHoldemPlayerView(
                    player.SeatNumber,
                    player.PersonaId,
                    player.Stack,
                    player.StreetContribution,
                    player.TotalContribution,
                    player.HasFolded,
                    player.IsAllIn,
                    cardCount,
                    canSeeCards ? player.HoleCards.ToList() : null,
                    player.Winnings);
            })
            .ToList();

        var options = viewerSeatNumber is not null && viewerSeatNumber == state.SeatToActNumber ? GetActionOptions(state) : null;

        return new TexasHoldemHandView(
            state.HandId,
            state.HandNumber,
            state.Street,
            state.ButtonSeatNumber,
            state.SmallBlindSeatNumber,
            state.BigBlindSeatNumber,
            state.CommunityCards.ToList(),
            state.PotTotal,
            state.CurrentBet,
            state.SeatToActNumber,
            options,
            players,
            state.Pots.Select(pot => new TexasHoldemPotView(pot.Amount, pot.EligibleSeatNumbers.ToList())).ToList(),
            state.IsComplete);
    }

    private TexasHoldemStepResult ApplyActionInternal(TexasHoldemHandState state, PlayerAction action, bool wasTimeout)
    {
        if (state.IsComplete)
        {
            return TexasHoldemStepResult.Failure("The hand is complete.");
        }

        if (state.SeatToActNumber != action.SeatNumber)
        {
            return TexasHoldemStepResult.Failure($"It is not seat {action.SeatNumber}'s turn to act.");
        }

        var player = state.GetPlayer(action.SeatNumber);
        var options = BuildActionOptions(state, player);
        var option = options.GetAction(action.Type);
        if (option is null)
        {
            var allowed = string.Join(", ", options.Actions.Select(available => available.Type));
            return TexasHoldemStepResult.Failure($"{action.Type} is not allowed. Allowed actions: {allowed}.");
        }

        var amountToCallBefore = Math.Max(0, state.CurrentBet - player.StreetContribution);
        var currentBetBefore = state.CurrentBet;
        var potBefore = state.PotTotal;
        var betsThisStreetBefore = state.BetsThisStreet;
        var amountAdded = 0L;
        switch (action.Type)
        {
            case PlayerActionType.Fold:
                player.HasFolded = true;
                break;

            case PlayerActionType.Check:
                break;

            case PlayerActionType.Call:
                amountAdded = option.MinimumAmount;
                PutChipsIn(player, amountAdded);
                break;

            case PlayerActionType.Bet:
            case PlayerActionType.Raise:
                // A fixed size (fixed limit, or an all-in that is the only option) ignores the amount sent.
                var raiseTo = action.Amount == 0 || option.MinimumAmount == option.MaximumAmount ? option.MinimumAmount : action.Amount;
                if (raiseTo < option.MinimumAmount || raiseTo > option.MaximumAmount)
                {
                    return TexasHoldemStepResult.Failure(
                        $"{action.Type} must be to between {option.MinimumAmount} and {option.MaximumAmount}.");
                }

                var context = CreateContext(state);
                var isFullRaise = BettingStructureFactory.Create(state.Settings).IsFullRaise(context, raiseTo);
                amountAdded = raiseTo - player.StreetContribution;
                PutChipsIn(player, amountAdded);
                if (isFullRaise)
                {
                    state.BetsThisStreet++;
                    state.LastFullRaiseSize = raiseTo - state.CurrentBet;
                    state.FullRaiseLevel = raiseTo;
                }

                state.CurrentBet = raiseTo;
                state.LastAggressorSeatNumber = player.SeatNumber;
                break;

            default:
                return TexasHoldemStepResult.Failure($"Unknown action {action.Type}.");
        }

        player.HasActedThisStreet = true;
        player.ActedAtFullRaiseLevel = state.FullRaiseLevel;
        player.ActedAtCurrentBet = state.CurrentBet;
        state.ActionHistory.Add(new TexasHoldemActionRecord(
            state.Street,
            player.SeatNumber,
            ToActionKind(action.Type),
            amountAdded,
            amountToCallBefore,
            currentBetBefore,
            potBefore,
            betsThisStreetBefore,
            wasTimeout));

        var events = new List<GameEvent>
        {
            new PlayerActedEvent(
                player.SeatNumber,
                action.Type,
                amountAdded,
                player.StreetContribution,
                player.Stack,
                player.IsAllIn,
                wasTimeout,
                state.PotTotal),
        };

        AdvanceAction(state, events, player.SeatNumber);
        return new TexasHoldemStepResult(true, null, events, action);
    }

    private static ActionOptions BuildActionOptions(TexasHoldemHandState state, HandPlayerState player)
    {
        var amountToCall = Math.Max(0, state.CurrentBet - player.StreetContribution);
        var actions = new List<AvailableAction> { new(PlayerActionType.Fold, 0, 0) };

        if (amountToCall > 0)
        {
            var callAmount = Math.Min(amountToCall, player.Stack);
            actions.Add(new AvailableAction(PlayerActionType.Call, callAmount, callAmount));
        }
        else
        {
            actions.Add(new AvailableAction(PlayerActionType.Check, 0, 0));
        }

        var canReopen = !player.HasActedThisStreet
            || player.ActedAtFullRaiseLevel < state.FullRaiseLevel
            || FacesFullRaiseFromShortAllIns(state, player);
        var opponentCanRespond = state.Players.Any(other => other.SeatNumber != player.SeatNumber && other.CanAct);
        if (player.Stack > amountToCall && canReopen && opponentCanRespond)
        {
            var playerMaximumTo = player.StreetContribution + player.Stack;
            var range = BettingStructureFactory.Create(state.Settings).GetRaiseRange(CreateContext(state), playerMaximumTo);
            if (range is not null)
            {
                var type = state.CurrentBet == 0 ? PlayerActionType.Bet : PlayerActionType.Raise;
                actions.Add(new AvailableAction(
                    type,
                    Math.Min(range.MinimumTo, playerMaximumTo),
                    Math.Min(range.MaximumTo, playerMaximumTo)));
            }
        }

        return new ActionOptions(player.SeatNumber, actions);
    }

    /// <summary>
    /// No-limit: several short all-in raises re-open betting for a player who has already acted when, together, they
    /// add up to at least a full raise over the bet that player last matched (TDA rule).
    /// </summary>
    private static bool FacesFullRaiseFromShortAllIns(TexasHoldemHandState state, HandPlayerState player)
    {
        if (state.Settings.BettingStructure != BettingStructureType.NoLimit)
        {
            return false;
        }

        var minimumRaise = Math.Max(state.LastFullRaiseSize, state.Settings.BigBlind);
        return state.CurrentBet - player.ActedAtCurrentBet >= minimumRaise;
    }

    private static BettingRoundContext CreateContext(TexasHoldemHandState state)
    {
        return new BettingRoundContext(
            state.Street,
            state.CurrentBet,
            state.LastFullRaiseSize,
            state.BetsThisStreet,
            state.Players.Count(player => !player.HasFolded),
            state.FullRaiseLevel);
    }

    private static void AssignButtonAndBlinds(TexasHoldemHandState state, int? previousButtonSeatNumber)
    {
        var ordered = state.Players.OrderBy(player => player.SeatNumber).ToList();
        var button = previousButtonSeatNumber is null
            ? ordered[0]
            : state.FindPlayersClockwiseAfter(previousButtonSeatNumber.Value).First();

        state.ButtonSeatNumber = button.SeatNumber;
        if (ordered.Count == 2)
        {
            state.SmallBlindSeatNumber = button.SeatNumber;
            state.BigBlindSeatNumber = state.FindPlayersClockwiseAfter(button.SeatNumber).First().SeatNumber;
            return;
        }

        state.SmallBlindSeatNumber = state.FindPlayersClockwiseAfter(button.SeatNumber).First().SeatNumber;
        state.BigBlindSeatNumber = state.FindPlayersClockwiseAfter(state.SmallBlindSeatNumber).First().SeatNumber;
    }

    private static void PostBlind(TexasHoldemHandState state, List<GameEvent> events, int seatNumber, long amount, BlindType blindType)
    {
        var player = state.GetPlayer(seatNumber);
        var posted = Math.Min(amount, player.Stack);
        var potBefore = state.PotTotal;
        PutChipsIn(player, posted);
        var kind = blindType switch
        {
            BlindType.SmallBlind => TexasHoldemActionKind.SmallBlind,
            BlindType.BigBlind => TexasHoldemActionKind.BigBlind,
            _ => TexasHoldemActionKind.EntryBlind,
        };
        state.ActionHistory.Add(new TexasHoldemActionRecord(Street.PreFlop, seatNumber, kind, posted, 0, 0, potBefore, 0, false));
        events.Add(new BlindPostedEvent(seatNumber, blindType, posted, player.Stack, player.IsAllIn));
    }

    private static TexasHoldemActionKind ToActionKind(PlayerActionType actionType)
    {
        return actionType switch
        {
            PlayerActionType.Fold => TexasHoldemActionKind.Fold,
            PlayerActionType.Check => TexasHoldemActionKind.Check,
            PlayerActionType.Call => TexasHoldemActionKind.Call,
            PlayerActionType.Bet => TexasHoldemActionKind.Bet,
            _ => TexasHoldemActionKind.Raise,
        };
    }

    /// <summary>New or returning players outside the blinds post a live big blind to be dealt in.</summary>
    private static void PostEntryBlinds(TexasHoldemHandState state, List<GameEvent> events, IReadOnlyList<GameSeat> seats)
    {
        if (state.Players.Count <= 2)
        {
            return;
        }

        var entrySeatNumbers = seats
            .Where(seat => seat.MustPostEntryBlind)
            .Select(seat => seat.SeatNumber)
            .Where(seatNumber => seatNumber != state.SmallBlindSeatNumber && seatNumber != state.BigBlindSeatNumber)
            .ToHashSet();

        foreach (var player in state.FindPlayersClockwiseAfter(state.BigBlindSeatNumber))
        {
            if (entrySeatNumbers.Contains(player.SeatNumber))
            {
                PostBlind(state, events, player.SeatNumber, state.Settings.BigBlind, BlindType.EntryBlind);
            }
        }
    }

    private static void DealHoleCards(TexasHoldemHandState state, List<GameEvent> events)
    {
        var dealingOrder = state.FindPlayersClockwiseAfter(state.ButtonSeatNumber).ToList();
        for (var round = 0; round < HoleCardCount; round++)
        {
            foreach (var player in dealingOrder)
            {
                player.HoleCards.Add(DrawCard(state));
            }
        }

        events.Add(new HoleCardsDealtEvent(dealingOrder.Select(player => player.SeatNumber).ToList(), HoleCardCount));
        foreach (var player in dealingOrder)
        {
            events.Add(new PrivateHoleCardsEvent(player.SeatNumber, player.HoleCards.ToList()) { Audience = EventAudience.Seat(player.SeatNumber) });
        }
    }

    private static Card DrawCard(TexasHoldemHandState state)
    {
        var card = state.Deck[state.DeckPosition];
        state.DeckPosition++;
        return card;
    }

    private static void PutChipsIn(HandPlayerState player, long amount)
    {
        player.Stack -= amount;
        player.StreetContribution += amount;
        player.TotalContribution += amount;
    }

    private void AdvanceAction(TexasHoldemHandState state, List<GameEvent> events, int afterSeatNumber)
    {
        while (true)
        {
            if (state.Players.Count(player => !player.HasFolded) == 1)
            {
                FinishUncontested(state, events);
                return;
            }

            var next = GetNextToAct(state, afterSeatNumber);
            if (next is not null)
            {
                state.SeatToActNumber = next.SeatNumber;
                events.Add(new PlayerToActEvent(next.SeatNumber, BuildActionOptions(state, next)));
                return;
            }

            state.SeatToActNumber = null;
            if (state.Street == Street.River)
            {
                Showdown(state, events);
                return;
            }

            DealNextStreet(state, events);
            afterSeatNumber = state.ButtonSeatNumber;
        }
    }

    private static HandPlayerState? GetNextToAct(TexasHoldemHandState state, int afterSeatNumber)
    {
        var playersWhoCanAct = state.Players.Count(player => player.CanAct);
        foreach (var player in state.FindPlayersClockwiseAfter(afterSeatNumber))
        {
            if (!player.CanAct)
            {
                continue;
            }

            if (player.StreetContribution < state.CurrentBet)
            {
                return player;
            }

            if (!player.HasActedThisStreet && playersWhoCanAct > 1)
            {
                return player;
            }
        }

        return null;
    }

    private static void DealNextStreet(TexasHoldemHandState state, List<GameEvent> events)
    {
        foreach (var player in state.Players)
        {
            player.StreetContribution = 0;
            player.HasActedThisStreet = false;
            player.ActedAtFullRaiseLevel = 0;
            player.ActedAtCurrentBet = 0;
        }

        state.CurrentBet = 0;
        state.FullRaiseLevel = 0;
        state.LastFullRaiseSize = 0;
        state.BetsThisStreet = 0;
        state.LastAggressorSeatNumber = null;
        state.Street++;

        state.BurnedCards.Add(DrawCard(state));
        var cardCount = state.Street == Street.Flop ? 3 : 1;
        var dealt = new List<Card>(cardCount);
        for (var index = 0; index < cardCount; index++)
        {
            dealt.Add(DrawCard(state));
        }

        state.CommunityCards.AddRange(dealt);
        if (state.Players.Count(player => player.CanAct) < 2)
        {
            state.WasRunOut = true;
        }

        events.Add(new CommunityCardsDealtEvent(state.Street, dealt, state.CommunityCards.ToList()));
    }

    private static void ReturnUncalledBet(TexasHoldemHandState state, List<GameEvent> events)
    {
        var ordered = state.Players.OrderByDescending(player => player.TotalContribution).ToList();
        var top = ordered[0];
        var secondHighest = ordered.Skip(1).Select(player => player.TotalContribution).DefaultIfEmpty(0).Max();
        var excess = top.TotalContribution - secondHighest;
        if (excess <= 0)
        {
            return;
        }

        top.TotalContribution -= excess;
        top.StreetContribution -= Math.Min(excess, top.StreetContribution);
        top.Stack += excess;
        events.Add(new UncalledBetReturnedEvent(top.SeatNumber, excess));
    }

    private static void CalculatePots(TexasHoldemHandState state)
    {
        var contributions = state.Players
            .Select(player => new PotContribution(player.SeatNumber, player.TotalContribution, player.HasFolded))
            .ToList();
        state.Pots = PotCalculator.Calculate(contributions).ToList();
    }

    private static void FinishUncontested(TexasHoldemHandState state, List<GameEvent> events)
    {
        state.SeatToActNumber = null;
        ReturnUncalledBet(state, events);
        CalculatePots(state);

        var winner = state.Players.Single(player => !player.HasFolded);
        for (var potIndex = 0; potIndex < state.Pots.Count; potIndex++)
        {
            var pot = state.Pots[potIndex];
            winner.Stack += pot.Amount;
            winner.Winnings += pot.Amount;
            events.Add(new PotAwardedEvent(potIndex, pot.Amount, [new PotShare(winner.SeatNumber, pot.Amount)], null));
        }

        CompleteHand(state, events);
    }

    private static void Showdown(TexasHoldemHandState state, List<GameEvent> events)
    {
        state.Street = Street.Showdown;
        ReturnUncalledBet(state, events);
        CalculatePots(state);

        var contenders = state.Players.Where(player => !player.HasFolded).ToList();
        var handValues = contenders.ToDictionary(
            player => player.SeatNumber,
            player => HandEvaluator.Evaluate([.. player.HoleCards, .. state.CommunityCards]));

        RevealHands(state, events, contenders, handValues);

        for (var potIndex = 0; potIndex < state.Pots.Count; potIndex++)
        {
            AwardPot(state, events, potIndex, handValues);
        }

        CompleteHand(state, events);
    }

    /// <summary>
    /// The last aggressor on the river shows first (else the first player left of the button), then clockwise. A player
    /// only has to show when their hand can still win or tie a pot they are in; otherwise it is mucked. When the board
    /// was run out because players were all-in, every hand is shown.
    /// </summary>
    private static void RevealHands(
        TexasHoldemHandState state,
        List<GameEvent> events,
        List<HandPlayerState> contenders,
        Dictionary<int, HandValue> handValues)
    {
        var aggressor = state.LastAggressorSeatNumber is not null ? state.GetPlayerOrDefault(state.LastAggressorSeatNumber.Value) : null;
        var order = aggressor is not null && !aggressor.HasFolded
            ? [aggressor, .. state.FindPlayersClockwiseAfter(aggressor.SeatNumber).Where(player => player != aggressor)]
            : state.FindPlayersClockwiseAfter(state.ButtonSeatNumber).ToList();

        var bestShownScoreByPot = new Dictionary<int, int>();
        foreach (var player in order.Where(contenders.Contains))
        {
            var value = handValues[player.SeatNumber];
            var potIndexes = Enumerable.Range(0, state.Pots.Count)
                .Where(potIndex => state.Pots[potIndex].EligibleSeatNumbers.Contains(player.SeatNumber))
                .ToList();
            var mustShow = state.WasRunOut || potIndexes.Any(potIndex =>
                !bestShownScoreByPot.TryGetValue(potIndex, out var bestScore) || value.Score >= bestScore);

            if (!mustShow)
            {
                events.Add(new HandMuckedEvent(player.SeatNumber));
                continue;
            }

            player.HasShownCards = true;
            events.Add(new HandShownEvent(player.SeatNumber, player.HoleCards.ToList(), value.Category, value.Description));
            foreach (var potIndex in potIndexes)
            {
                if (!bestShownScoreByPot.TryGetValue(potIndex, out var bestScore) || value.Score > bestScore)
                {
                    bestShownScoreByPot[potIndex] = value.Score;
                }
            }
        }
    }

    /// <summary>Splits a pot between tied winners; odd chips go to the winners closest to the left of the button.</summary>
    private static void AwardPot(TexasHoldemHandState state, List<GameEvent> events, int potIndex, Dictionary<int, HandValue> handValues)
    {
        var pot = state.Pots[potIndex];
        var eligible = pot.EligibleSeatNumbers.Where(handValues.ContainsKey).ToList();
        if (eligible.Count == 0)
        {
            return;
        }

        var bestScore = eligible.Max(seatNumber => handValues[seatNumber].Score);
        var winners = state.FindPlayersClockwiseAfter(state.ButtonSeatNumber)
            .Where(player => eligible.Contains(player.SeatNumber) && handValues[player.SeatNumber].Score == bestScore)
            .ToList();

        var share = pot.Amount / winners.Count;
        var oddChips = pot.Amount % winners.Count;
        var shares = new List<PotShare>();
        for (var index = 0; index < winners.Count; index++)
        {
            var amount = share + (index < oddChips ? 1 : 0);
            winners[index].Stack += amount;
            winners[index].Winnings += amount;
            shares.Add(new PotShare(winners[index].SeatNumber, amount));
        }

        events.Add(new PotAwardedEvent(potIndex, pot.Amount, shares, handValues[winners[0].SeatNumber].Description));
    }

    private static void CompleteHand(TexasHoldemHandState state, List<GameEvent> events)
    {
        state.Street = Street.Complete;
        state.SeatToActNumber = null;
        events.Add(new HandCompletedEvent(
            state.HandId,
            state.Players.Select(player => new SeatStack(player.SeatNumber, player.PersonaId, player.Stack)).ToList()));
    }
}
