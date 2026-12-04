using AiPoker.Games.Cards;

namespace AiPoker.Games.Cards.Tests;

public class DeckTests
{
    [Test]
    public void CreateStandard_GivenNothing_Returns52UniqueCards()
    {
        var deck = Deck.CreateStandard();

        deck.Count.ShouldBe(52);
        deck.Distinct().Count().ShouldBe(52);
    }

    [Test]
    public void CreateShuffled_GivenCryptographicShuffler_ReturnsSameCardsInDifferentOrder()
    {
        var shuffler = new CryptographicShuffler();

        var first = Deck.CreateShuffled(shuffler);
        var second = Deck.CreateShuffled(shuffler);

        first.OrderBy(card => card.ToString()).ShouldBe(Deck.CreateStandard().OrderBy(card => card.ToString()));
        first.SequenceEqual(second).ShouldBeFalse();
    }
}
