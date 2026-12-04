using AiPoker.Games.Abstractions;

namespace AiPoker.SampleBot.Tests;

public class SimpleStrategyTests
{
    private static readonly PlayerActionType[] FacingBet = [PlayerActionType.Fold, PlayerActionType.Call, PlayerActionType.Raise];
    private static readonly PlayerActionType[] Unopened = [PlayerActionType.Fold, PlayerActionType.Check, PlayerActionType.Bet];

    [TestCase("As Ah", "", 2)]
    [TestCase("9c 9d", "", 2)]
    [TestCase("4c 4d", "", 1)]
    [TestCase("Ks Qd", "", 1)]
    [TestCase("Ks 3d", "", 1)]
    [TestCase("7s 2d", "", 0)]
    [TestCase("Js 3d", "Jh 8c 2d", 2)]
    [TestCase("7s 2d", "7h Kc Qd", 1)]
    [TestCase("Ks 3d", "8h 5c 2d", 0)]
    public void ScoreHand_GivenCards_ReturnsExpectedStrength(string hole, string board, int expected)
    {
        SimpleStrategy.ScoreHand(Split(hole), Split(board)).ShouldBe(expected);
    }

    [TestCase("As Ah", PlayerActionType.Raise)]
    [TestCase("Ks Qd", PlayerActionType.Call)]
    [TestCase("7s 2d", PlayerActionType.Fold)]
    public void ChooseAction_GivenFacingBet_PicksByStrength(string hole, PlayerActionType expected)
    {
        SimpleStrategy.ChooseAction(Split(hole), [], FacingBet).ShouldBe(expected);
    }

    [TestCase("As Ah", PlayerActionType.Bet)]
    [TestCase("7s 2d", PlayerActionType.Check)]
    public void ChooseAction_GivenUnopenedPot_NeverFoldsWhenCheckIsFree(string hole, PlayerActionType expected)
    {
        SimpleStrategy.ChooseAction(Split(hole), Split("8h 5c 3d"), Unopened).ShouldBe(expected);
    }

    [Test]
    public void ChooseAction_GivenStrongHandButRaiseCapped_Calls()
    {
        SimpleStrategy.ChooseAction(Split("As Ah"), [], [PlayerActionType.Fold, PlayerActionType.Call]).ShouldBe(PlayerActionType.Call);
    }

    private static List<string> Split(string cards)
    {
        return cards.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
