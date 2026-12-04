using System.Text.Json;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Api;

namespace AiPoker.Web.Tests.Api;

public class HandViewReaderTests
{
    [Test]
    public void Read_GivenApiJson_ReadsCardsOptionsAndPlayers()
    {
        var json = JsonDocument.Parse("""
            {"handId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001","handNumber":2,"street":"Flop","buttonSeatNumber":1,"smallBlindSeatNumber":1,"bigBlindSeatNumber":4,
             "communityCards":["As","Kd","2c"],"potTotal":8,"currentBet":0,"seatToActNumber":4,
             "myActionOptions":{"seatNumber":4,"actions":[{"type":"Check","minimumAmount":0,"maximumAmount":0},{"type":"Bet","minimumAmount":2,"maximumAmount":2}]},
             "players":[{"seatNumber":4,"personaId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0002","stack":96,"streetContribution":0,"totalContribution":4,"hasFolded":false,"isAllIn":false,"cardCount":2,"cards":["Ah","Ad"],"winnings":0},
                        {"seatNumber":1,"personaId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0003","stack":96,"streetContribution":0,"totalContribution":4,"hasFolded":false,"isAllIn":false,"cardCount":2,"cards":null,"winnings":0}],
             "pots":[{"amount":8,"eligibleSeatNumbers":[1,4]}],"isComplete":false}
            """).RootElement;

        var hand = HandViewReader.Read(json);

        hand.ShouldNotBeNull();
        hand.Street.ShouldBe("Flop");
        hand.CommunityCards.ShouldBe(["As", "Kd", "2c"]);
        hand.MyActionOptions!.Actions.Select(action => action.Type).ShouldBe([PlayerActionType.Check, PlayerActionType.Bet]);
        hand.GetPlayer(4)!.Cards.ShouldBe(["Ah", "Ad"]);
        hand.GetPlayer(1)!.Cards.ShouldBeNull();
    }

    [Test]
    public void Read_GivenNull_ReturnsNull()
    {
        HandViewReader.Read(null).ShouldBeNull();
    }

    [Test]
    public void Read_GivenJsonNull_ReturnsNull()
    {
        HandViewReader.Read(JsonDocument.Parse("null").RootElement).ShouldBeNull();
    }
}
