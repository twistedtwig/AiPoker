using System.Text.Json;
using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem.Events;
using AiPoker.Games.TexasHoldem.Tests.Support;

namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemEngineBettingTests
{
    [Test]
    public void ApplyAction_GivenFixedLimit_UsesSmallBetBeforeTurnAndBigBetAfter()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        engine.GetActionOptions(state)!.Find(PlayerActionType.Raise).ShouldBe(new AvailableAction(PlayerActionType.Raise, 4, 4));
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Call);
        engine.Act(state, 3, PlayerActionType.Check);

        state.Street.ShouldBe(Street.Flop);
        state.SeatToActNumber.ShouldBe(2);
        engine.GetActionOptions(state)!.Find(PlayerActionType.Bet).ShouldBe(new AvailableAction(PlayerActionType.Bet, 2, 2));
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 3, PlayerActionType.Check);
        engine.Act(state, 1, PlayerActionType.Check);

        state.Street.ShouldBe(Street.Turn);
        engine.GetActionOptions(state)!.Find(PlayerActionType.Bet).ShouldBe(new AvailableAction(PlayerActionType.Bet, 4, 4));
    }

    [Test]
    public void ApplyAction_GivenFourBetsMultiway_RemovesRaiseOption()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Raise);
        engine.Act(state, 3, PlayerActionType.Raise);

        state.CurrentBet.ShouldBe(8);
        var options = engine.GetActionOptions(state)!;
        options.SeatNumber.ShouldBe(1);
        options.Allows(PlayerActionType.Raise).ShouldBeFalse();
        options.Find(PlayerActionType.Call)!.MinimumAmount.ShouldBe(4);
    }

    [Test]
    public void ApplyAction_GivenHeadsUp_DoesNotCapRaises()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Raise);
        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Raise);

        state.CurrentBet.ShouldBe(10);
        engine.GetActionOptions(state)!.Allows(PlayerActionType.Raise).ShouldBeTrue();
    }

    [Test]
    public void ApplyAction_GivenLimpersReachBigBlind_BigBlindMayCheckOrRaise()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Call);

        state.SeatToActNumber.ShouldBe(3);
        var options = engine.GetActionOptions(state)!;
        options.Allows(PlayerActionType.Check).ShouldBeTrue();
        options.Allows(PlayerActionType.Raise).ShouldBeTrue();
        options.Allows(PlayerActionType.Call).ShouldBeFalse();
    }

    [Test]
    public void ApplyAction_GivenHeadsUpAfterFlop_BigBlindActsFirst()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);

        state.Street.ShouldBe(Street.Flop);
        state.SeatToActNumber.ShouldBe(2);
    }

    [Test]
    public void ApplyAction_GivenAllFoldToBigBlind_BigBlindWinsAndUncalledBlindIsReturned()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        engine.Act(state, 1, PlayerActionType.Fold);
        var result = engine.Act(state, 2, PlayerActionType.Fold);

        state.IsComplete.ShouldBeTrue();
        result.Events.OfType<UncalledBetReturnedEvent>().Single().ShouldBe(new UncalledBetReturnedEvent(3, 1));
        result.Events.OfType<PotAwardedEvent>().Single().Amount.ShouldBe(2);
        result.Events.OfType<HandShownEvent>().ShouldBeEmpty();
        state.GetPlayer(1).Stack.ShouldBe(100);
        state.GetPlayer(2).Stack.ShouldBe(99);
        state.GetPlayer(3).Stack.ShouldBe(101);
    }

    [Test]
    public void ApplyAction_GivenWrongSeat_RejectsAndLeavesStateUnchanged()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();
        var before = JsonSerializer.Serialize(state, TexasHoldemGameEngine.JsonOptions);

        var result = engine.ApplyAction(state, new PlayerAction(2, PlayerActionType.Call));

        result.Success.ShouldBeFalse();
        result.Error.ShouldNotBeNull().ShouldContain("not seat 2's turn");
        JsonSerializer.Serialize(state, TexasHoldemGameEngine.JsonOptions).ShouldBe(before);
    }

    [TestCase(PlayerActionType.Check)]
    [TestCase(PlayerActionType.Bet)]
    public void ApplyAction_GivenActionNotAllowed_Rejects(PlayerActionType type)
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        var result = engine.ApplyAction(state, new PlayerAction(1, type));

        result.Success.ShouldBeFalse();
        result.Error.ShouldNotBeNull().ShouldContain("not allowed");
    }

    [TestCase(3)]
    [TestCase(6)]
    public void ApplyAction_GivenFixedLimitRaiseOfWrongSize_Rejects(long amount)
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        var result = engine.ApplyAction(state, new PlayerAction(1, PlayerActionType.Raise, amount));

        result.Success.ShouldBeFalse();
    }

    [Test]
    public void ApplyAction_GivenAllInRaiseUnderHalfABet_DoesNotReopenBettingForPlayersWhoActed()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3, stack: 7).Start();
        PlayToTurn(engine, state);

        engine.Act(state, 2, PlayerActionType.Bet);
        engine.GetActionOptions(state)!.Find(PlayerActionType.Raise).ShouldBe(new AvailableAction(PlayerActionType.Raise, 5, 5));
        engine.Act(state, 3, PlayerActionType.Raise, 5);
        state.GetPlayer(3).IsAllIn.ShouldBeTrue();
        engine.Act(state, 1, PlayerActionType.Call);

        var options = engine.GetActionOptions(state)!;
        options.SeatNumber.ShouldBe(2);
        options.Allows(PlayerActionType.Raise).ShouldBeFalse();
        options.Find(PlayerActionType.Call)!.MinimumAmount.ShouldBe(1);
    }

    [Test]
    public void ApplyAction_GivenFullRaiseAfterIncompleteRaise_ReopensBetting()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3, stack: 7).Start();
        PlayToTurn(engine, state);

        engine.Act(state, 2, PlayerActionType.Bet);
        engine.Act(state, 3, PlayerActionType.Raise, 5);
        engine.Act(state, 1, PlayerActionType.Raise);

        state.CurrentBet.ShouldBe(9);
        engine.GetActionOptions(state)!.Allows(PlayerActionType.Raise).ShouldBeTrue();
    }

    [Test]
    public void ApplyAction_GivenAllInRaiseOfHalfABetOrMore_CountsAsFullRaise()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3, stack: 8).Start();
        PlayToTurn(engine, state);

        engine.Act(state, 2, PlayerActionType.Bet);
        engine.Act(state, 3, PlayerActionType.Raise, 6);
        engine.Act(state, 1, PlayerActionType.Call);

        engine.GetActionOptions(state)!.Allows(PlayerActionType.Raise).ShouldBeTrue();
    }

    [Test]
    public void ApplyTimeout_GivenBetToCall_Folds()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        var result = engine.ApplyTimeout(state);

        result.Success.ShouldBeTrue();
        result.Events.OfType<PlayerActedEvent>().Single().ShouldSatisfyAllConditions(
            acted => acted.ActionType.ShouldBe(PlayerActionType.Fold),
            acted => acted.WasTimeout.ShouldBeTrue());
        state.IsComplete.ShouldBeTrue();
    }

    [Test]
    public void ApplyTimeout_GivenNothingToCall_Checks()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();
        engine.Act(state, 1, PlayerActionType.Call);

        var result = engine.ApplyTimeout(state);

        result.Events.OfType<PlayerActedEvent>().Single().ActionType.ShouldBe(PlayerActionType.Check);
        state.Street.ShouldBe(Street.Flop);
    }

    [Test]
    public void ApplyTimeout_GivenCompletedHand_Fails()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();
        engine.Act(state, 1, PlayerActionType.Fold);

        engine.ApplyTimeout(state).Success.ShouldBeFalse();
    }

    [Test]
    public void ApplyAction_GivenNoLimit_MinimumRaiseIsLastRaiseSizeAndMaximumIsStack()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSettings(TexasHoldemSettings.DefaultNoLimit)
            .WithSeat(1).WithSeat(2)
            .Start();

        engine.GetActionOptions(state)!.Find(PlayerActionType.Raise).ShouldBe(new AvailableAction(PlayerActionType.Raise, 4, 100));
        engine.Act(state, 1, PlayerActionType.Raise, 10);

        engine.GetActionOptions(state)!.Find(PlayerActionType.Raise).ShouldBe(new AvailableAction(PlayerActionType.Raise, 18, 100));
    }

    private static void PlayToTurn(TexasHoldemEngine engine, State.TexasHoldemHandState state)
    {
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Call);
        engine.Act(state, 3, PlayerActionType.Check);
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 3, PlayerActionType.Check);
        engine.Act(state, 1, PlayerActionType.Check);
        state.Street.ShouldBe(Street.Turn);
    }
}
