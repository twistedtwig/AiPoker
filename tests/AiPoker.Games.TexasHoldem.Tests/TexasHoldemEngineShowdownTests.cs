using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.Events;
using AiPoker.Games.TexasHoldem.State;
using AiPoker.Games.TexasHoldem.Tests.Support;

namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemEngineShowdownTests
{
    private const string NeutralBoard = "2c 7d 9h Jc 3s";

    [Test]
    public void Showdown_GivenBetterHand_WinsWholePot()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();

        var events = CheckDownHeadsUp(engine, state);

        state.IsComplete.ShouldBeTrue();
        state.CommunityCards.ShouldBe(Card.ParseMany(NeutralBoard));
        var award = events.OfType<PotAwardedEvent>().Single();
        award.Winners.ShouldBe([new PotShare(1, 4)]);
        award.WinningHandDescription.ShouldBe("Pair of Aces");
        state.GetPlayer(1).Stack.ShouldBe(102);
        state.GetPlayer(2).Stack.ShouldBe(98);
    }

    [Test]
    public void Showdown_GivenLoserActsAfterWinnerShows_LoserMucks()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "Ks Kh", [2] = "As Ah" }, NeutralBoard)
            .Start();

        var events = CheckDownHeadsUp(engine, state);

        events.OfType<HandShownEvent>().Single().SeatNumber.ShouldBe(2);
        events.OfType<HandMuckedEvent>().Single().SeatNumber.ShouldBe(1);
        state.GetPlayer(1).HasShownCards.ShouldBeFalse();
    }

    [Test]
    public void Showdown_GivenRiverBettor_BettorShowsFirst()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        for (var street = 0; street < 2; street++)
        {
            engine.Act(state, 2, PlayerActionType.Check);
            engine.Act(state, 1, PlayerActionType.Check);
        }

        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 1, PlayerActionType.Bet);
        var result = engine.Act(state, 2, PlayerActionType.Call);

        result.Events.OfType<HandShownEvent>().Single().SeatNumber.ShouldBe(1);
        result.Events.OfType<HandMuckedEvent>().Single().SeatNumber.ShouldBe(2);
    }

    [Test]
    public void Showdown_GivenTie_SplitsPotWithOddChipToFirstWinnerLeftOfButton()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2).WithSeat(3)
            .WithCards([2, 3, 1], new Dictionary<int, string> { [1] = "2c 3d", [2] = "4c 5d", [3] = "6c 7d" }, "As Ks Qs Js Ts")
            .Start();

        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Fold);
        engine.Act(state, 3, PlayerActionType.Check);
        TexasHoldemStepResult? last = null;
        for (var street = 0; street < 3; street++)
        {
            engine.Act(state, 3, PlayerActionType.Check);
            last = engine.Act(state, 1, PlayerActionType.Check);
        }

        var award = last!.Events.OfType<PotAwardedEvent>().Single();
        award.Amount.ShouldBe(5);
        award.Winners.ShouldBe([new PotShare(3, 3), new PotShare(1, 2)]);
        award.WinningHandDescription.ShouldBe("Royal flush");
    }

    [Test]
    public void Showdown_GivenShortStackAllIn_ShortStackOnlyWinsMainPot()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1, stack: 6).WithSeat(2).WithSeat(3)
            .WithCards([2, 3, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh", [3] = "Qs Qh" }, NeutralBoard)
            .Start();

        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Raise);
        engine.Act(state, 3, PlayerActionType.Raise);
        engine.Act(state, 1, PlayerActionType.Call);
        state.GetPlayer(1).IsAllIn.ShouldBeTrue();
        engine.Act(state, 2, PlayerActionType.Call);
        TexasHoldemStepResult? last = null;
        for (var street = 0; street < 3; street++)
        {
            engine.Act(state, 2, PlayerActionType.Check);
            last = engine.Act(state, 3, PlayerActionType.Check);
        }

        state.Pots.Select(pot => pot.Amount).ShouldBe([18L, 4L]);
        state.Pots[0].EligibleSeatNumbers.ShouldBe([1, 2, 3]);
        state.Pots[1].EligibleSeatNumbers.ShouldBe([2, 3]);
        var awards = last!.Events.OfType<PotAwardedEvent>().ToList();
        awards[0].Winners.ShouldBe([new PotShare(1, 18)]);
        awards[1].Winners.ShouldBe([new PotShare(2, 4)]);
        state.GetPlayer(1).Stack.ShouldBe(18);
        state.GetPlayer(2).Stack.ShouldBe(96);
        state.GetPlayer(3).Stack.ShouldBe(92);
    }

    [Test]
    public void StartHand_GivenEveryoneAllInFromBlinds_RunsOutBoardAndShowsAllHands()
    {
        var (_, state, events) = new HandBuilder()
            .WithSeat(1, stack: 1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();

        state.IsComplete.ShouldBeTrue();
        state.WasRunOut.ShouldBeTrue();
        state.CommunityCards.Count.ShouldBe(5);
        events.OfType<CommunityCardsDealtEvent>().Select(dealt => dealt.Street).ShouldBe([Street.Flop, Street.Turn, Street.River]);
        events.OfType<HandShownEvent>().Count().ShouldBe(2);
        events.OfType<UncalledBetReturnedEvent>().Single().ShouldBe(new UncalledBetReturnedEvent(2, 1));
        state.GetPlayer(1).Stack.ShouldBe(2);
        state.GetPlayer(2).Stack.ShouldBe(99);
    }

    [Test]
    public void Showdown_GivenBurnCards_BurnsOneBeforeEachStreet()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();

        CheckDownHeadsUp(engine, state);

        state.BurnedCards.Count.ShouldBe(3);
        state.DeckPosition.ShouldBe(4 + 3 + 5);
        state.BurnedCards.Intersect(state.CommunityCards).ShouldBeEmpty();
    }

    private static List<GameEvent> CheckDownHeadsUp(TexasHoldemEngine engine, TexasHoldemHandState state)
    {
        var events = new List<GameEvent>();
        events.AddRange(engine.Act(state, 1, PlayerActionType.Call).Events);
        events.AddRange(engine.Act(state, 2, PlayerActionType.Check).Events);
        for (var street = 0; street < 3; street++)
        {
            events.AddRange(engine.Act(state, 2, PlayerActionType.Check).Events);
            events.AddRange(engine.Act(state, 1, PlayerActionType.Check).Events);
        }

        return events;
    }
}
