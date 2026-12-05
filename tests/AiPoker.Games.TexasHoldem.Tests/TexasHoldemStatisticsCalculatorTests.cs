using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.Statistics;
using AiPoker.Games.TexasHoldem.Tests.Support;

namespace AiPoker.Games.TexasHoldem.Tests;

/// <summary>
/// Heads-up with seats 1 and 2 and no previous button: seat 1 is the button and small blind and acts first pre-flop;
/// seat 2 is the big blind and acts first after the flop. Hole cards are dealt starting with seat 2.
/// </summary>
public class TexasHoldemStatisticsCalculatorTests
{
    private const string NeutralBoard = "2c 7d 9h Jc 3s";

    [Test]
    public void Calculate_GivenPreFlopRaiseAndFold_CountsEntryAggressionAndFoldToRaise()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "5h 4c", [2] = "As Ah" }, NeutralBoard)
            .Start();
        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Fold);

        var counters = TexasHoldemStatisticsCalculator.Calculate(state);

        var raiser = counters[1];
        raiser.HandsDealt.ShouldBe(1);
        raiser.VoluntarilyEntered.ShouldBe(1);
        raiser.ActedPreFlop.ShouldBe(1);
        raiser.BetOrRaisedPreFlop.ShouldBe(1);
        raiser.FacedRaisePreFlop.ShouldBe(0);
        raiser.SawFlop.ShouldBe(0);
        raiser.HandsWon.ShouldBe(1);
        raiser.WonWithoutShowdown.ShouldBe(1);
        raiser.WonWithoutBestHand.ShouldBe(1);
        raiser.NetChips.ShouldBe(2);

        var folder = counters[2];
        folder.VoluntarilyEntered.ShouldBe(0);
        folder.ActionsTaken.ShouldBe(1);
        folder.Folds.ShouldBe(1);
        folder.FacedRaisePreFlop.ShouldBe(1);
        folder.FoldedToRaisePreFlop.ShouldBe(1);
        folder.HandsWon.ShouldBe(0);
        folder.NetChips.ShouldBe(-2);
    }

    [Test]
    public void Calculate_GivenHandCheckedDownToShowdown_CountsStreetsSeenChecksAndShowdown()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        for (var street = 0; street < 3; street++)
        {
            engine.Act(state, 2, PlayerActionType.Check);
            engine.Act(state, 1, PlayerActionType.Check);
        }

        var counters = TexasHoldemStatisticsCalculator.Calculate(state);

        counters[1].VoluntarilyEntered.ShouldBe(1);
        counters[2].VoluntarilyEntered.ShouldBe(0);
        counters[1].FacedRaisePreFlop.ShouldBe(0);
        foreach (var seatNumber in new[] { 1, 2 })
        {
            counters[seatNumber].SawFlop.ShouldBe(1);
            counters[seatNumber].SawTurn.ShouldBe(1);
            counters[seatNumber].SawRiver.ShouldBe(1);
            counters[seatNumber].WentToShowdown.ShouldBe(1);
            counters[seatNumber].ActedRiver.ShouldBe(1);
            counters[seatNumber].BetOrRaisedFlop.ShouldBe(0);
        }

        counters[1].Checks.ShouldBe(3);
        counters[2].Checks.ShouldBe(4);
        counters[1].HandsWon.ShouldBe(1);
        counters[1].WonWithoutShowdown.ShouldBe(0);
        counters[1].WonWithoutBestHand.ShouldBe(0);
    }

    [Test]
    public void Calculate_GivenFlopBetRaisedAndFolded_CountsFlopAggressionAndFoldToRaise()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "As Ah", [2] = "Ks Kh" }, NeutralBoard)
            .Start();
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 2, PlayerActionType.Bet);
        engine.Act(state, 1, PlayerActionType.Raise);
        engine.Act(state, 2, PlayerActionType.Fold);

        var counters = TexasHoldemStatisticsCalculator.Calculate(state);

        counters[2].BetOrRaisedFlop.ShouldBe(1);
        counters[2].FacedRaiseFlop.ShouldBe(1);
        counters[2].FoldedToRaiseFlop.ShouldBe(1);
        counters[1].BetOrRaisedFlop.ShouldBe(1);
        counters[1].FacedRaiseFlop.ShouldBe(1);
        counters[1].FoldedToRaiseFlop.ShouldBe(0);
        counters[1].SawTurn.ShouldBe(0);
        counters[1].WonWithoutBestHand.ShouldBe(0);
    }

    [TestCase("2c 3d", "As Ah", 1)]
    [TestCase("As Ah", "2c 3d", 0)]
    public void Calculate_GivenTurnCall_CountsAChaseOnlyWhenBehindWithoutTheOdds(string callerCards, string bettorCards, int expectedChase)
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = callerCards, [2] = bettorCards }, "Ks 9h 7c 4d Qc")
            .Start();
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 1, PlayerActionType.Check);
        engine.Act(state, 2, PlayerActionType.Bet);
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        engine.Act(state, 1, PlayerActionType.Check);

        var counters = TexasHoldemStatisticsCalculator.Calculate(state);

        counters[1].CalledOnTurn.ShouldBe(1);
        counters[1].ChasedRiver.ShouldBe(expectedChase);
        counters[2].CalledOnTurn.ShouldBe(0);
    }

    [Test]
    public void FindFullBoard_GivenHandEndedPreFlop_CompletesTheBoardFromTheDeckInDealingOrder()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "5h 4c", [2] = "As Ah" }, NeutralBoard)
            .Start();
        engine.Act(state, 1, PlayerActionType.Fold);

        TexasHoldemStatisticsCalculator.FindFullBoard(state).ShouldBe(Card.ParseMany(NeutralBoard));
    }

    [Test]
    public void Calculate_GivenUnfinishedHand_Throws()
    {
        var (_, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        Should.Throw<InvalidOperationException>(() => TexasHoldemStatisticsCalculator.Calculate(state));
    }

    [Test]
    public void ActionHistory_GivenHandWithBlindsAndActions_RecordsWhatEachPlayerFaced()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();
        engine.Act(state, 1, PlayerActionType.Raise);

        state.ActionHistory.Count.ShouldBe(3);
        state.ActionHistory[0].IsBlind.ShouldBeTrue();
        state.ActionHistory[1].IsBlind.ShouldBeTrue();
        var raise = state.ActionHistory[2];
        raise.SeatNumber.ShouldBe(1);
        raise.AmountToCallBefore.ShouldBe(1);
        raise.CurrentBetBefore.ShouldBe(2);
        raise.PotBefore.ShouldBe(3);
        raise.AmountAdded.ShouldBe(3);
    }
}
