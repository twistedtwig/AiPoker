using AiPoker.Web.Components.Poker;
using AiPoker.Web.Tests.Support;

namespace AiPoker.Web.Tests.Components;

public class PokerTableTests : ComponentTestBase
{
    [Test]
    public void Render_GivenSixSeatTable_RendersEverySeatWithFreeSeatButtonsForObserver()
    {
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers());

        var component = Render<PokerTable>(parameters => parameters.Add(poker => poker.Table, table));

        component.FindAll(".seat").Count.ShouldBe(6);
        component.FindAll(".take-seat").Count.ShouldBe(4);
        component.Find("[data-seat='1'] .seat-name").TextContent.ShouldContain("Alice");
        component.Find("[data-seat='4'] .ai-badge").TextContent.ShouldBe("AI");
        component.FindAll("[data-seat='1'] .ai-badge").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenSeatedPlayer_HidesSitHereButtons()
    {
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1);

        var component = Render<PokerTable>(parameters => parameters.Add(poker => poker.Table, table));

        component.FindAll(".take-seat").ShouldBeEmpty();
        component.Find("[data-seat='1']").ClassList.ShouldContain("seat-mine");
    }

    [Test]
    public void Render_GivenHandInProgress_ShowsOwnCardsFaceUpAndCardBacksForOthers()
    {
        var hand = TestTables.Hand(4, null, aliceCards: ["As", "Kd"]);
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand);

        var component = Render<PokerTable>(parameters => parameters
            .Add(poker => poker.Table, table)
            .Add(poker => poker.Hand, hand));

        component.FindAll("[data-seat='1'] .face-up").Select(card => card.GetAttribute("data-card")).ShouldBe(["As", "Kd"]);
        component.FindAll("[data-seat='1'] .card-back").ShouldBeEmpty();
        component.FindAll("[data-seat='4'] .card-back").Count.ShouldBe(2);
        component.FindAll("[data-seat='4'] .face-up").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenShowdown_ShowsOtherPlayersShownCards()
    {
        var hand = TestTables.Hand(null, null, aliceCards: ["As", "Kd"], robotCards: ["Qh", "Qc"], board: ["2c", "7d", "9s", "Jh", "3c"]);
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand);

        var component = Render<PokerTable>(parameters => parameters
            .Add(poker => poker.Table, table)
            .Add(poker => poker.Hand, hand));

        component.FindAll("[data-seat='4'] .face-up").Select(card => card.GetAttribute("data-card")).ShouldBe(["Qh", "Qc"]);
        component.FindAll(".community-cards .face-up").Count.ShouldBe(5);
    }

    [Test]
    public void Render_GivenHand_MarksDealerBlindsAndSeatToAct()
    {
        var hand = TestTables.Hand(4, null, aliceCards: ["As", "Kd"]);
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand);

        var component = Render<PokerTable>(parameters => parameters
            .Add(poker => poker.Table, table)
            .Add(poker => poker.Hand, hand));

        component.Find("[data-seat='1'] .marker-dealer").TextContent.ShouldBe("D");
        component.FindAll("[data-seat='1'] .marker-blind").Select(marker => marker.TextContent).ShouldBe(["SB"]);
        component.FindAll("[data-seat='4'] .marker-blind").Select(marker => marker.TextContent).ShouldBe(["BB"]);
        component.Find("[data-seat='4']").ClassList.ShouldContain("seat-to-act");
        component.Find("[data-seat='4'] .seat-bet").TextContent.ShouldContain("2");
    }

    [Test]
    public void Render_GivenActionDeadline_ShowsCountdown()
    {
        var hand = TestTables.Hand(4, null, aliceCards: ["As", "Kd"]);
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand);

        var component = Render<PokerTable>(parameters => parameters
            .Add(poker => poker.Table, table)
            .Add(poker => poker.Hand, hand)
            .Add(poker => poker.ActionDeadlineUtc, TimeProvider.GetUtcNow().AddSeconds(12)));

        component.Find(".turn-countdown").TextContent.ShouldBe("12 s");
        TimeProvider.Advance(TimeSpan.FromSeconds(3));
        component.WaitForAssertion(() => component.Find(".turn-countdown").TextContent.ShouldBe("9 s"));
    }

    [Test]
    public void Render_GivenSitHereClicked_RaisesTakeSeatWithSeatNumber()
    {
        int? chosenSeat = null;
        var table = TestTables.Detail(TestTables.SixSeatsWithTwoPlayers());

        var component = Render<PokerTable>(parameters => parameters
            .Add(poker => poker.Table, table)
            .Add(poker => poker.OnTakeSeat, (int seatNumber) => chosenSeat = seatNumber));
        component.Find("[data-seat='3'] .take-seat").Click();

        chosenSeat.ShouldBe(3);
    }
}
