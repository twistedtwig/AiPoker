using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem.Tests.Support;

namespace AiPoker.Games.TexasHoldem.Tests;

public class TexasHoldemEngineViewTests
{
    [Test]
    public void GetView_GivenSeatedViewer_ShowsOnlyTheirOwnCards()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();

        var view = engine.GetView(state, 2);

        view.Players.Single(player => player.SeatNumber == 2).Cards.ShouldBe(state.GetPlayer(2).HoleCards);
        view.Players.Where(player => player.SeatNumber != 2).ShouldAllBe(player => player.Cards == null && player.CardCount == 2);
    }

    [Test]
    public void GetView_GivenObserver_ShowsNoHoleCards()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        var view = engine.GetView(state, null);

        view.Players.ShouldAllBe(player => player.Cards == null && player.CardCount == 2);
        view.MyActionOptions.ShouldBeNull();
    }

    [Test]
    public void GetView_GivenViewerToAct_IncludesTheirOptionsOnly()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).Start();

        engine.GetView(state, 1).MyActionOptions.ShouldNotBeNull();
        engine.GetView(state, 2).MyActionOptions.ShouldBeNull();
    }

    [Test]
    public void GetView_GivenFoldedPlayer_ShowsNoCardsForThem()
    {
        var (engine, state, _) = new HandBuilder().WithSeat(1).WithSeat(2).WithSeat(3).Start();
        engine.Act(state, 1, PlayerActionType.Fold);

        var view = engine.GetView(state, 1);

        var folded = view.Players.Single(player => player.SeatNumber == 1);
        folded.Cards.ShouldBeNull();
        folded.CardCount.ShouldBe(0);
    }

    [Test]
    public void GetView_GivenShowdown_ObserverSeesShownHandsButNotMuckedOnes()
    {
        var (engine, state, _) = new HandBuilder()
            .WithSeat(1).WithSeat(2)
            .WithCards([2, 1], new Dictionary<int, string> { [1] = "Ks Kh", [2] = "As Ah" }, "2c 7d 9h Jc 3s")
            .Start();
        engine.Act(state, 1, PlayerActionType.Call);
        engine.Act(state, 2, PlayerActionType.Check);
        for (var street = 0; street < 3; street++)
        {
            engine.Act(state, 2, PlayerActionType.Check);
            engine.Act(state, 1, PlayerActionType.Check);
        }

        var view = engine.GetView(state, null);

        view.Players.Single(player => player.SeatNumber == 2).Cards.ShouldNotBeNull();
        view.Players.Single(player => player.SeatNumber == 1).Cards.ShouldBeNull();
    }
}
