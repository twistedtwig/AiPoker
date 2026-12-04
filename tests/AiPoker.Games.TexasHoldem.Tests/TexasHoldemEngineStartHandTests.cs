using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.Events;
using AiPoker.Games.TexasHoldem.Tests.Support;

namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemEngineStartHandTests
{
    [Test]
    public void StartHand_GivenHeadsUp_ButtonPostsSmallBlindAndActsFirst()
    {
        var (_, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        state.ButtonSeatNumber.ShouldBe(1);
        state.SmallBlindSeatNumber.ShouldBe(1);
        state.BigBlindSeatNumber.ShouldBe(2);
        state.SeatToActNumber.ShouldBe(1);
        state.GetPlayer(1).Stack.ShouldBe(99);
        state.GetPlayer(2).Stack.ShouldBe(98);
    }

    [Test]
    public void StartHand_GivenThreePlayers_BlindsAreLeftOfButtonAndFirstToActIsLeftOfBigBlind()
    {
        var (_, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        state.ButtonSeatNumber.ShouldBe(1);
        state.SmallBlindSeatNumber.ShouldBe(2);
        state.BigBlindSeatNumber.ShouldBe(3);
        state.SeatToActNumber.ShouldBe(1);
    }

    [TestCase(3, 5, 1, 3)]
    [TestCase(5, 1, 3, 5)]
    [TestCase(1, 3, 5, 1)]
    [TestCase(4, 5, 1, 3)]
    public void StartHand_GivenPreviousButtonAndGapsBetweenSeats_MovesButtonToNextPlayer(
        int previousButton,
        int expectedButton,
        int expectedSmallBlind,
        int expectedBigBlind)
    {
        var (_, state, _) = new HandBuilder().WithSeat(1).WithSeat(3).WithSeat(5).WithPreviousButton(previousButton).Start();

        state.ButtonSeatNumber.ShouldBe(expectedButton);
        state.SmallBlindSeatNumber.ShouldBe(expectedSmallBlind);
        state.BigBlindSeatNumber.ShouldBe(expectedBigBlind);
    }

    [TestCase(1)]
    [TestCase(0)]
    public void StartHand_GivenFewerThanTwoPlayersWithChips_Fails(int playersWithChips)
    {
        var seats = new List<GameSeat> { new(1, Guid.NewGuid(), 0, false), new(2, Guid.NewGuid(), 0, false) };
        for (var index = 0; index < playersWithChips; index++)
        {
            seats[index] = seats[index] with { Stack = 100 };
        }

        var result = new TexasHoldemEngine(new CryptographicShuffler())
            .StartHand(TexasHoldemSettings.DefaultFixedLimit, Guid.NewGuid(), 1, seats, null);

        result.Success.ShouldBeFalse();
        result.State.ShouldBeNull();
    }

    [Test]
    public void StartHand_GivenPlayerWithNoChips_DealsThemOut()
    {
        var (_, state, _) = new HandBuilder().WithSeat(1).WithSeat(2, stack: 0).WithSeat(3).Start();

        state.Players.Select(player => player.SeatNumber).ShouldBe([1, 3]);
    }

    [Test]
    public void StartHand_GivenInvalidSettings_Fails()
    {
        var settings = TexasHoldemSettings.DefaultFixedLimit with { SmallBlind = 5, BigBlind = 2 };
        var seats = new List<GameSeat> { new(1, Guid.NewGuid(), 100, false), new(2, Guid.NewGuid(), 100, false) };

        var result = new TexasHoldemEngine(new CryptographicShuffler()).StartHand(settings, Guid.NewGuid(), 1, seats, null);

        result.Success.ShouldBeFalse();
        result.Error.ShouldNotBeNull().ShouldContain("small blind");
    }

    [Test]
    public void StartHand_GivenPlayers_DealsTwoUniqueCardsToEachOneAtATimeFromLeftOfButton()
    {
        var (_, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2).WithSeat(3)
            .WithCards([2, 3, 1], new Dictionary<int, string> { [1] = "As Ad", [2] = "Ks Kd", [3] = "Qs Qd" })
            .Start();

        state.GetPlayer(1).HoleCards.ShouldBe(Card.ParseMany("As Ad"));
        state.GetPlayer(2).HoleCards.ShouldBe(Card.ParseMany("Ks Kd"));
        state.GetPlayer(3).HoleCards.ShouldBe(Card.ParseMany("Qs Qd"));
        state.Players.SelectMany(player => player.HoleCards).Distinct().Count().ShouldBe(6);
    }

    [Test]
    public void StartHand_GivenPlayers_HoleCardsAreOnlySentToTheirOwner()
    {
        var (_, state, events) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        var publicDeal = events.OfType<HoleCardsDealtEvent>().Single();
        publicDeal.Audience.IsEveryone.ShouldBeTrue();
        publicDeal.SeatNumbers.ShouldBe([2, 3, 1]);
        publicDeal.CardsPerPlayer.ShouldBe(2);

        var privateDeals = events.OfType<PrivateHoleCardsEvent>().ToList();
        privateDeals.Count.ShouldBe(3);
        foreach (var privateDeal in privateDeals)
        {
            privateDeal.Audience.SeatNumber.ShouldBe(privateDeal.SeatNumber);
            privateDeal.Cards.ShouldBe(state.GetPlayer(privateDeal.SeatNumber).HoleCards);
        }

        events.Where(gameEvent => gameEvent.Audience.IsEveryone)
            .ShouldNotContain(gameEvent => gameEvent is PrivateHoleCardsEvent);
    }

    [Test]
    public void StartHand_GivenNewPlayerOutsideBlinds_PostsLiveEntryBlindAndGetsOption()
    {
        var (engine, state, events) = new HandBuilder()
            .WithSeat(1).WithSeat(2).WithSeat(3).WithSeat(4, mustPostEntryBlind: true)
            .Start();

        events.OfType<BlindPostedEvent>().ShouldContain(blind => blind.SeatNumber == 4 && blind.BlindType == BlindType.EntryBlind && blind.Amount == 2);
        state.SeatToActNumber.ShouldBe(4);
        engine.GetActionOptions(state)!.Allows(PlayerActionType.Check).ShouldBeTrue();
    }

    [Test]
    public void StartHand_GivenNewPlayerInBigBlind_PostsOnlyTheBigBlind()
    {
        var (_, _, events) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3, mustPostEntryBlind: true).Start();

        events.OfType<BlindPostedEvent>().Count(blind => blind.SeatNumber == 3).ShouldBe(1);
    }

    [Test]
    public void StartHand_GivenSmallBlindShortStack_PostsAllInForLess()
    {
        var (_, state, events) = new HandBuilder().WithSeat(1).WithSeat(2, stack: 1).WithSeat(3).Start();

        var smallBlind = events.OfType<BlindPostedEvent>().Single(blind => blind.BlindType == BlindType.SmallBlind);
        smallBlind.Amount.ShouldBe(1);
        smallBlind.IsAllIn.ShouldBeTrue();
        state.CurrentBet.ShouldBe(2);
    }
}
