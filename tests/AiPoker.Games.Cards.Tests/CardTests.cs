using AiPoker.Games.Cards;

namespace AiPoker.Games.Cards.Tests;

public class CardTests
{
    [TestCase("As", Rank.Ace, Suit.Spades)]
    [TestCase("Td", Rank.Ten, Suit.Diamonds)]
    [TestCase("2c", Rank.Two, Suit.Clubs)]
    [TestCase("kh", Rank.King, Suit.Hearts)]
    public void Parse_GivenValidText_ReturnsCard(string text, Rank expectedRank, Suit expectedSuit)
    {
        var card = Card.Parse(text);

        card.ShouldBe(new Card(expectedRank, expectedSuit));
    }

    [TestCase("")]
    [TestCase("A")]
    [TestCase("1s")]
    [TestCase("Ax")]
    [TestCase("10s")]
    public void TryParse_GivenInvalidText_ReturnsFalse(string text)
    {
        Card.TryParse(text, out _).ShouldBeFalse();
    }

    [Test]
    public void ToString_GivenEveryCard_RoundTripsThroughParse()
    {
        foreach (var card in Deck.CreateStandard())
        {
            Card.Parse(card.ToString()).ShouldBe(card);
        }
    }

    [TestCase("As Kd", 2)]
    [TestCase("AsKdQh", 3)]
    [TestCase("As,Kd", 2)]
    public void ParseMany_GivenCardList_ReturnsAllCards(string text, int expectedCount)
    {
        Card.ParseMany(text).Count.ShouldBe(expectedCount);
    }

    [Test]
    public void JsonSerialization_GivenCard_UsesShortText()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(Card.Parse("Qh"));

        json.ShouldBe("\"Qh\"");
        System.Text.Json.JsonSerializer.Deserialize<Card>(json).ShouldBe(Card.Parse("Qh"));
    }
}
