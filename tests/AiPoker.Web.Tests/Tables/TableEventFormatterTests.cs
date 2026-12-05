using System.Text.Json;
using AiPoker.Contracts.Realtime;
using AiPoker.Web.Tables;
using AiPoker.Web.Tests.Support;

namespace AiPoker.Web.Tests.Tables;

public class TableEventFormatterTests
{
    [Test]
    public void Format_GivenHandStarted_DescribesButtonAndBlinds()
    {
        var envelope = TestTables.Envelope("HandStartedEvent", new { handId = Guid.NewGuid(), handNumber = 7, buttonSeatNumber = 2, smallBlindSeatNumber = 3, bigBlindSeatNumber = 4, seats = Array.Empty<object>() });

        TableEventFormatter.Format(envelope).ShouldBe("Hand #7 started. Dealer: seat 2, small blind: seat 3, big blind: seat 4");
    }

    [TestCase("SmallBlind", false, "Seat 3 posted small blind 1")]
    [TestCase("BigBlind", false, "Seat 3 posted big blind 1")]
    [TestCase("EntryBlind", true, "Seat 3 posted entry blind 1 (all-in)")]
    public void Format_GivenBlindPosted_NamesTheBlind(string blindType, bool isAllIn, string expected)
    {
        var envelope = TestTables.Envelope("BlindPostedEvent", new { seatNumber = 3, blindType, amount = 1, stack = 99, isAllIn });

        TableEventFormatter.Format(envelope).ShouldBe(expected);
    }

    [Test]
    public void Format_GivenHoleCardsDealt_ListsSeats()
    {
        var envelope = TestTables.Envelope("HoleCardsDealtEvent", new { seatNumbers = new[] { 1, 4 }, cardsPerPlayer = 2 });

        TableEventFormatter.Format(envelope).ShouldBe("Dealt 2 cards to seats 1, 4");
    }

    [Test]
    public void Format_GivenPrivateHoleCards_ShowsYourCards()
    {
        var envelope = TestTables.Envelope("PrivateHoleCardsEvent", new { seatNumber = 1, cards = new[] { "As", "Kd" } });

        TableEventFormatter.Format(envelope).ShouldBe("Your cards: As Kd");
    }

    [Test]
    public void Format_GivenPlayerToAct_SaysWhoActs()
    {
        var envelope = TestTables.Envelope("PlayerToActEvent", new { seatNumber = 4, options = new { seatNumber = 4, actions = Array.Empty<object>() } });

        TableEventFormatter.Format(envelope).ShouldBe("Seat 4 to act");
    }

    [TestCase("Fold", 0, 0, false, false, "Seat 4 folded")]
    [TestCase("Check", 0, 0, false, false, "Seat 4 checked")]
    [TestCase("Call", 2, 2, false, false, "Seat 4 called 2")]
    [TestCase("Bet", 2, 2, false, false, "Seat 4 bet 2")]
    [TestCase("Raise", 3, 4, false, false, "Seat 4 raised to 4")]
    [TestCase("Raise", 50, 52, true, false, "Seat 4 raised to 52 (all-in)")]
    [TestCase("Fold", 0, 0, false, true, "Seat 4 folded (timed out)")]
    public void Format_GivenPlayerActed_DescribesAction(string actionType, long amountAdded, long streetContribution, bool isAllIn, bool wasTimeout, string expected)
    {
        var envelope = TestTables.Envelope("PlayerActedEvent", new { seatNumber = 4, actionType, amountAdded, streetContribution, stack = 90, isAllIn, wasTimeout, potTotal = 10 });

        TableEventFormatter.Format(envelope).ShouldBe(expected);
    }

    [TestCase("Flop", new[] { "As", "Kd", "2c" }, "Flop: As Kd 2c")]
    [TestCase("Turn", new[] { "7h" }, "Turn: 7h")]
    [TestCase("River", new[] { "9s" }, "River: 9s")]
    public void Format_GivenCommunityCardsDealt_NamesStreetAndCards(string street, string[] cards, string expected)
    {
        var envelope = TestTables.Envelope("CommunityCardsDealtEvent", new { street, cards, board = cards });

        TableEventFormatter.Format(envelope).ShouldBe(expected);
    }

    [Test]
    public void Format_GivenUncalledBetReturned_SaysWhoGetsIt()
    {
        var envelope = TestTables.Envelope("UncalledBetReturnedEvent", new { seatNumber = 2, amount = 4 });

        TableEventFormatter.Format(envelope).ShouldBe("Uncalled 4 returned to seat 2");
    }

    [Test]
    public void Format_GivenHandShown_ShowsCardsAndDescription()
    {
        var envelope = TestTables.Envelope("HandShownEvent", new { seatNumber = 1, cards = new[] { "As", "Ad" }, category = "OnePair", description = "Pair of Aces" });

        TableEventFormatter.Format(envelope).ShouldBe("Seat 1 shows As Ad (Pair of Aces)");
    }

    [Test]
    public void Format_GivenHandMucked_SaysSeatMucks()
    {
        var envelope = TestTables.Envelope("HandMuckedEvent", new { seatNumber = 2 });

        TableEventFormatter.Format(envelope).ShouldBe("Seat 2 mucks");
    }

    [Test]
    public void Format_GivenPotAwardedToOneWinner_SaysWhoWinsWithWhat()
    {
        var envelope = TestTables.Envelope("PotAwardedEvent", new { potIndex = 0, amount = 12, winners = new[] { new { seatNumber = 1, amount = 12 } }, winningHandDescription = "Pair of Aces" });

        TableEventFormatter.Format(envelope).ShouldBe("Seat 1 wins 12 with Pair of Aces");
    }

    [Test]
    public void Format_GivenSidePotSplitWithoutShowdown_ListsWinners()
    {
        var envelope = TestTables.Envelope("PotAwardedEvent", new { potIndex = 1, amount = 20, winners = new[] { new { seatNumber = 1, amount = 10 }, new { seatNumber = 3, amount = 10 } }, winningHandDescription = (string?)null });

        TableEventFormatter.Format(envelope).ShouldBe("Seats 1, 3 split 20 from side pot 1");
    }

    [Test]
    public void Format_GivenHandCompleted_SaysHandComplete()
    {
        var envelope = TestTables.Envelope("HandCompletedEvent", new { handId = Guid.NewGuid(), finalStacks = Array.Empty<object>() });

        TableEventFormatter.Format(envelope).ShouldBe("Hand complete");
    }

    [Test]
    public void Format_GivenSeatTaken_NamesThePlayer()
    {
        var envelope = TestTables.Envelope(TableEventTypes.SeatTaken, new SeatChangedPayload(2, Guid.NewGuid(), "Alice", false, 0, "Seated"));

        TableEventFormatter.Format(envelope).ShouldBe("Alice sat down in seat 2");
    }

    [Test]
    public void Format_GivenSeatVacated_SaysSeatIsFree()
    {
        var envelope = TestTables.Envelope(TableEventTypes.SeatVacated, new SeatChangedPayload(2, null, null, false, 0, "Empty"));

        TableEventFormatter.Format(envelope).ShouldBe("Seat 2 is now free");
    }

    [Test]
    public void Format_GivenStackChanged_ShowsNewStack()
    {
        var envelope = TestTables.Envelope(TableEventTypes.StackChanged, new SeatChangedPayload(2, Guid.NewGuid(), "Alice", false, 150, "Seated"));

        TableEventFormatter.Format(envelope).ShouldBe("Seat 2 now has 150 chips");
    }

    [TestCase("Playing", "Seat 2 is playing")]
    [TestCase("SittingOut", "Seat 2 is sitting out")]
    [TestCase("Seated", "Seat 2 is seated")]
    public void Format_GivenSeatStatusChanged_DescribesStatus(string status, string expected)
    {
        var envelope = TestTables.Envelope(TableEventTypes.SeatStatusChanged, new SeatChangedPayload(2, Guid.NewGuid(), "Alice", false, 150, status));

        TableEventFormatter.Format(envelope).ShouldBe(expected);
    }

    [Test]
    public void Format_GivenTurnTimerStarted_ReturnsNull()
    {
        var envelope = TestTables.Envelope(TableEventTypes.TurnTimerStarted, new TurnTimerStartedPayload(Guid.NewGuid(), 4, DateTimeOffset.UtcNow.AddSeconds(30)));

        TableEventFormatter.Format(envelope).ShouldBeNull();
    }

    [Test]
    public void Format_GivenNextHandScheduled_SaysHowLongUntilItStarts()
    {
        var occurredUtc = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var envelope = TestTables.Envelope(TableEventTypes.NextHandScheduled, new NextHandScheduledPayload(occurredUtc.AddSeconds(5)), occurredUtc);

        TableEventFormatter.Format(envelope).ShouldBe("Next hand starts in 5 seconds");
    }

    [Test]
    public void Format_GivenHandCancelledWithoutPayload_SaysHandWasCancelled()
    {
        var envelope = new TableEventEnvelope(TestTables.TableId, null, TableEventTypes.HandCancelled, default, DateTimeOffset.UtcNow);

        TableEventFormatter.Format(envelope).ShouldBe("The hand was cancelled");
    }

    [Test]
    public void Format_GivenUnknownEvent_ReturnsNull()
    {
        var envelope = TestTables.Envelope("SomethingNewEvent", new { seatNumber = 1 });

        TableEventFormatter.Format(envelope).ShouldBeNull();
    }

    [Test]
    public void Format_GivenPayloadMissingProperties_DoesNotThrow()
    {
        var envelope = new TableEventEnvelope(TestTables.TableId, null, "PlayerActedEvent", JsonDocument.Parse("{}").RootElement, DateTimeOffset.UtcNow);

        Should.NotThrow(() => TableEventFormatter.Format(envelope));
    }
}
