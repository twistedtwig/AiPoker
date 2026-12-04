using AiPoker.Web.Components.Poker;

namespace AiPoker.Web.Tests.Components;

public class PlayingCardTests : ComponentTestBase
{
    [TestCase("As", "A", "♠", "card-black")]
    [TestCase("Kh", "K", "♥", "card-red")]
    [TestCase("Td", "10", "♦", "card-red")]
    [TestCase("2c", "2", "♣", "card-black")]
    public void Render_GivenCardCode_DrawsRankSuitAndColour(string code, string rank, string suit, string colourClass)
    {
        var card = Render<PlayingCard>(parameters => parameters.Add(component => component.Code, code));

        card.Find(".card-rank").TextContent.ShouldBe(rank);
        card.Find(".card-suit").TextContent.ShouldBe(suit);
        card.Find(".playing-card").ClassList.ShouldContain(colourClass);
        card.Find(".playing-card").GetAttribute("data-card").ShouldBe(code);
    }

    [Test]
    public void Render_GivenFaceDown_DrawsCardBackWithoutRank()
    {
        var card = Render<PlayingCard>(parameters => parameters
            .Add(component => component.Code, "As")
            .Add(component => component.FaceDown, true));

        card.Find(".playing-card").ClassList.ShouldContain("card-back");
        card.FindAll(".card-rank").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenInvalidCode_DrawsCardBack()
    {
        var card = Render<PlayingCard>(parameters => parameters.Add(component => component.Code, "??"));

        card.Find(".playing-card").ClassList.ShouldContain("card-back");
    }
}
