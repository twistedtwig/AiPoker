using System.Text.Json;
using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemGameEngineTests
{
    private readonly ICardGameEngine _engine = TexasHoldemGameEngine.CreateFixedLimit(new CryptographicShuffler());

    [Test]
    public void StartHand_GivenJsonSettings_ReturnsStateThatCanBeContinuedFromJson()
    {
        var request = new GameStartRequest(
            Guid.NewGuid(),
            1,
            _engine.CreateDefaultSettingsJson(),
            [new GameSeat(1, Guid.NewGuid(), 100, false), new GameSeat(2, Guid.NewGuid(), 100, false)],
            null);

        var start = _engine.StartHand(request);
        start.Success.ShouldBeTrue(start.Error);
        var snapshot = _engine.GetSnapshot(start.StateJson!);
        snapshot.SeatToActNumber.ShouldBe(1);
        snapshot.ActionOptions.ShouldNotBeNull();

        var step = _engine.ApplyAction(start.StateJson!, new PlayerAction(1, PlayerActionType.Fold));

        step.Success.ShouldBeTrue(step.Error);
        var completed = _engine.GetSnapshot(step.StateJson);
        completed.IsComplete.ShouldBeTrue();
        completed.Seats.Single(seat => seat.SeatNumber == 2).Stack.ShouldBe(101);
    }

    [Test]
    public void SummariseHand_GivenFinishedHand_ReportsPotPlayersAndWinner()
    {
        var start = _engine.StartHand(new GameStartRequest(
            Guid.NewGuid(),
            1,
            _engine.CreateDefaultSettingsJson(),
            [new GameSeat(1, Guid.NewGuid(), 100, false), new GameSeat(2, Guid.NewGuid(), 100, false)],
            null));
        var step = _engine.ApplyAction(start.StateJson!, new PlayerAction(1, PlayerActionType.Fold));

        var summary = _engine.SummariseHand(step.StateJson);

        summary.PotTotal.ShouldBe(2);
        summary.PlayersAtStart.ShouldBe(2);
        summary.PlayersAtEnd.ShouldBe(1);
        var folder = summary.Seats.Single(seat => seat.SeatNumber == 1);
        folder.NetCredits.ShouldBe(-1);
        folder.IsWinner.ShouldBeFalse();
        folder.StillInAtEnd.ShouldBeFalse();
        var winner = summary.Seats.Single(seat => seat.SeatNumber == 2);
        winner.AmountWon.ShouldBe(2);
        winner.NetCredits.ShouldBe(1);
        winner.IsWinner.ShouldBeTrue();
    }

    [Test]
    public void SummariseHand_GivenUnfinishedHand_Throws()
    {
        var start = _engine.StartHand(new GameStartRequest(
            Guid.NewGuid(),
            1,
            _engine.CreateDefaultSettingsJson(),
            [new GameSeat(1, Guid.NewGuid(), 100, false), new GameSeat(2, Guid.NewGuid(), 100, false)],
            null));

        Should.Throw<InvalidOperationException>(() => _engine.SummariseHand(start.StateJson!));
    }

    [Test]
    public void ApplyAction_GivenRejectedAction_ReturnsOriginalStateJson()
    {
        var start = _engine.StartHand(new GameStartRequest(
            Guid.NewGuid(),
            1,
            _engine.CreateDefaultSettingsJson(),
            [new GameSeat(1, Guid.NewGuid(), 100, false), new GameSeat(2, Guid.NewGuid(), 100, false)],
            null));

        var step = _engine.ApplyAction(start.StateJson!, new PlayerAction(2, PlayerActionType.Check));

        step.Success.ShouldBeFalse();
        step.StateJson.ShouldBe(start.StateJson);
    }

    [Test]
    public void ValidateSettings_GivenDefaultSettings_ReturnsNoErrors()
    {
        _engine.ValidateSettings(_engine.CreateDefaultSettingsJson()).ShouldBeEmpty();
    }

    [Test]
    public void ValidateSettings_GivenNoLimitSettingsForFixedLimitGame_ReturnsError()
    {
        var json = JsonSerializer.Serialize(TexasHoldemSettings.DefaultNoLimit, TexasHoldemGameEngine.JsonOptions);

        _engine.ValidateSettings(json).ShouldContain(error => error.Contains("FixedLimit"));
    }

    [TestCase("not json")]
    [TestCase("null")]
    public void ValidateSettings_GivenUnreadableSettings_ReturnsError(string json)
    {
        _engine.ValidateSettings(json).ShouldNotBeEmpty();
    }

    [Test]
    public void GetSettingsSummary_GivenDefaultFixedLimit_ReturnsTwoFourWithBuyInRange()
    {
        var summary = _engine.GetSettingsSummary(_engine.CreateDefaultSettingsJson());

        summary.ShouldBe(new GameSettingsSummary("FixedLimit", 1, 2, 2, 4, 8, 200, 30, 5));
    }

    [Test]
    public void SerializeState_GivenState_StoresCardsAsShortText()
    {
        var start = _engine.StartHand(new GameStartRequest(
            Guid.NewGuid(),
            1,
            _engine.CreateDefaultSettingsJson(),
            [new GameSeat(1, Guid.NewGuid(), 100, false), new GameSeat(2, Guid.NewGuid(), 100, false)],
            null));

        var state = TexasHoldemGameEngine.DeserializeState(start.StateJson!);

        state.Deck.Count.ShouldBe(52);
        start.StateJson!.ShouldContain($"\"{state.Deck[0]}\"");
    }
}
