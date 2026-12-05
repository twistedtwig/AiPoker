using AiPoker.Contracts.Realtime;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Tables;
using AiPoker.Web.Tests.Support;

namespace AiPoker.Web.Tests.Tables;

public class TableHelperTests
{
    [TestCase("As", "A", "♠", false)]
    [TestCase("Td", "10", "♦", true)]
    [TestCase("7h", "7", "♥", true)]
    [TestCase("kc", "K", "♣", false)]
    public void TryParse_GivenCardCode_ReturnsRankSuitAndColour(string code, string rank, string suitSymbol, bool isRed)
    {
        CardFace.TryParse(code, out var face).ShouldBeTrue();

        face.Rank.ShouldBe(rank);
        face.SuitSymbol.ShouldBe(suitSymbol);
        face.IsRed.ShouldBe(isRed);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("1s")]
    [TestCase("Ax")]
    [TestCase("Asd")]
    public void TryParse_GivenInvalidCode_ReturnsFalse(string? code)
    {
        CardFace.TryParse(code, out _).ShouldBeFalse();
    }

    [Test]
    public void Description_GivenAceOfSpades_ReadsNaturally()
    {
        CardFace.TryParse("As", out var face);

        face.Description.ShouldBe("Ace of spades");
    }

    [TestCase(1, SeatMarker.Dealer | SeatMarker.SmallBlind)]
    [TestCase(4, SeatMarker.BigBlind)]
    [TestCase(2, SeatMarker.None)]
    public void GetMarkers_GivenHeadsUpHand_MarksButtonAndBlinds(int seatNumber, SeatMarker expected)
    {
        var hand = TestTables.Hand(1, null, null);

        SeatMarkers.GetMarkers(hand, seatNumber).ShouldBe(expected);
    }

    [Test]
    public void GetMarkers_GivenNoHand_ReturnsNone()
    {
        SeatMarkers.GetMarkers(null, 1).ShouldBe(SeatMarker.None);
    }

    [TestCase(1, "chip-white")]
    [TestCase(5, "chip-red")]
    [TestCase(25, "chip-green")]
    [TestCase(100, "chip-black")]
    [TestCase(500, "chip-purple")]
    public void GetCssClass_GivenAmount_ReturnsChipColour(long amount, string expected)
    {
        ChipColours.GetCssClass(amount).ShouldBe(expected);
    }

    [TestCase(10.0, 10)]
    [TestCase(9.2, 10)]
    [TestCase(0.0, 0)]
    [TestCase(-3.0, 0)]
    public void GetSecondsRemaining_GivenDeadline_RoundsUpAndNeverGoesNegative(double secondsAhead, int expected)
    {
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        Countdown.GetSecondsRemaining(now.AddSeconds(secondsAhead), now).ShouldBe(expected);
    }

    [Test]
    public void GetSecondsRemaining_GivenNoDeadline_ReturnsNull()
    {
        Countdown.GetSecondsRemaining(null, DateTimeOffset.UtcNow).ShouldBeNull();
    }

    [TestCase(PlayerActionType.Fold, 0, "Fold")]
    [TestCase(PlayerActionType.Check, 0, "Check")]
    [TestCase(PlayerActionType.Call, 2, "Call 2")]
    [TestCase(PlayerActionType.Bet, 4, "Bet 4")]
    [TestCase(PlayerActionType.Raise, 8, "Raise to 8")]
    public void Describe_GivenAction_ReturnsButtonLabel(PlayerActionType actionType, long amount, string expected)
    {
        ActionLabels.Describe(actionType, amount).ShouldBe(expected);
    }

    [TestCase(PlayerActionType.Raise, 4, 100, true)]
    [TestCase(PlayerActionType.Raise, 4, 4, false)]
    [TestCase(PlayerActionType.Call, 2, 50, false)]
    public void HasAmountChoice_GivenAction_IsTrueOnlyForVariableBetsAndRaises(PlayerActionType actionType, long minimum, long maximum, bool expected)
    {
        ActionLabels.HasAmountChoice(new AvailableAction(actionType, minimum, maximum)).ShouldBe(expected);
    }

    [TestCase(1, 4)]
    [TestCase(50, 50)]
    [TestCase(500, 100)]
    public void ClampAmount_GivenAmount_KeepsItWithinActionLimits(long amount, long expected)
    {
        ActionLabels.ClampAmount(new AvailableAction(PlayerActionType.Raise, 4, 100), amount).ShouldBe(expected);
    }

    [Test]
    public void Apply_GivenSeatsTakenForKnownTable_UpdatesSeatCount()
    {
        var table = new TableSummaryDto(TestTables.TableId, "Main", Guid.NewGuid(), "Hold'em", 6, 0, true, true, TestTables.FixedLimitInfo, Guid.NewGuid(), "Public", new TableRequirementsDto(null, null, null, "Any"), true, null);

        var update = LobbyTables.Apply([table], new LobbyEventEnvelope("SeatTaken", TestTables.TableId, 3, 6, true));

        update.RequiresReload.ShouldBeFalse();
        update.Tables.ShouldHaveSingleItem().SeatsTaken.ShouldBe(3);
    }

    [Test]
    public void Apply_GivenTableClosed_RemovesIt()
    {
        var table = new TableSummaryDto(TestTables.TableId, "Main", Guid.NewGuid(), "Hold'em", 6, 2, true, true, TestTables.FixedLimitInfo, Guid.NewGuid(), "Public", new TableRequirementsDto(null, null, null, "Any"), true, null);

        var update = LobbyTables.Apply([table], new LobbyEventEnvelope("TableClosed", TestTables.TableId, 0, 6, false));

        update.Tables.ShouldBeEmpty();
    }

    [Test]
    public void Apply_GivenUnknownOpenTable_RequiresReload()
    {
        var update = LobbyTables.Apply([], new LobbyEventEnvelope("TableOpened", Guid.NewGuid(), 0, 6, true));

        update.RequiresReload.ShouldBeTrue();
    }

    [TestCase(null, "unknown")]
    [TestCase("SittingOut", "sitting out")]
    [TestCase("Playing", "playing")]
    public void Describe_GivenSeatStatus_ReturnsFriendlyText(string? status, string expected)
    {
        SeatStatusText.Describe(status).ShouldBe(expected);
    }
}
