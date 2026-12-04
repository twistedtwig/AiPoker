using AiPoker.Games.Cards;

namespace AiPoker.Games.Cards.Tests;

public class HandEvaluatorTests
{
    [TestCase("As Ks Qs Js Ts 2d 3c", HandCategory.StraightFlush, "Royal flush")]
    [TestCase("9h 8h 7h 6h 5h Ad Ac", HandCategory.StraightFlush, "Straight flush, Nine high")]
    [TestCase("5d 4d 3d 2d Ad Kc Qc", HandCategory.StraightFlush, "Straight flush, Five high")]
    [TestCase("7c 7d 7h 7s Kd 2c 3c", HandCategory.FourOfAKind, "Four of a kind, Sevens")]
    [TestCase("Kc Kd Kh 2s 2d 9c 8c", HandCategory.FullHouse, "Full house, Kings full of Twos")]
    [TestCase("Kc Kd Kh 2s 2d 2c 8c", HandCategory.FullHouse, "Full house, Kings full of Twos")]
    [TestCase("Ah 9h 7h 4h 2h Kd Kc", HandCategory.Flush, "Flush, Ace high")]
    [TestCase("Ts 9d 8c 7h 6s 2d 2c", HandCategory.Straight, "Straight, Ten high")]
    [TestCase("Ad 2s 3c 4h 5d 9c Kc", HandCategory.Straight, "Straight, Five high")]
    [TestCase("Ad Ks Qc Jh Td 2c 3c", HandCategory.Straight, "Straight, Ace high")]
    [TestCase("6c 6d 6h As Kd 2c 3d", HandCategory.ThreeOfAKind, "Three of a kind, Sixes")]
    [TestCase("Jc Jd 4h 4s Ad 2c 3d", HandCategory.TwoPair, "Two pair, Jacks and Fours")]
    [TestCase("Jc Jd 9h 7s Ad 2c 3d", HandCategory.OnePair, "Pair of Jacks")]
    [TestCase("Ac Jd 9h 7s 5d 3c 2h", HandCategory.HighCard, "High card Ace")]
    public void Evaluate_GivenSevenCards_ReturnsBestCategory(string cards, HandCategory expectedCategory, string expectedDescription)
    {
        var value = HandEvaluator.Evaluate(Card.ParseMany(cards));

        value.Category.ShouldBe(expectedCategory);
        value.Description.ShouldBe(expectedDescription);
        value.BestCards.Count.ShouldBe(5);
    }

    [TestCase("6d 5s 4c 3h 2d", "5d 4s 3c 2h Ad", "the six-high straight beats the wheel")]
    [TestCase("Ac Ad Kh 9s 4d", "Ac Ad Qh Js Td", "the higher kicker wins")]
    [TestCase("Kc Kd 4h 4s Ad", "Kh Ks 4c 4d Qd", "two pair with the better kicker wins")]
    [TestCase("2h 3h 4h 5h 7h", "Ac Kd Qh Js Td", "a flush beats a straight")]
    [TestCase("2c 2d 2h 3s 3d", "Ah Kh 9h 7h 5h", "a full house beats a flush")]
    [TestCase("Ac Ad Ah 2s 2d", "Kc Kd Kh As Ad", "the higher trips decide a full house")]
    public void Evaluate_GivenTwoHands_RanksFirstAboveSecond(string winner, string loser, string because)
    {
        var winningValue = HandEvaluator.Evaluate(Card.ParseMany(winner));
        var losingValue = HandEvaluator.Evaluate(Card.ParseMany(loser));

        winningValue.Score.ShouldBeGreaterThan(losingValue.Score, because);
    }

    [Test]
    public void Evaluate_GivenBoardThatPlaysForBoth_ReturnsEqualScores()
    {
        var board = "As Ks Qd Jc Th";

        var first = HandEvaluator.Evaluate(Card.ParseMany($"{board} 2c 3d"));
        var second = HandEvaluator.Evaluate(Card.ParseMany($"{board} 4c 5d"));

        first.Score.ShouldBe(second.Score);
    }

    [TestCase("As Ks Qs Js")]
    [TestCase("As Ks Qs Js Ts 9s 8s 7s")]
    [TestCase("As As Qs Js Ts")]
    public void Evaluate_GivenInvalidCardSet_Throws(string cards)
    {
        Should.Throw<ArgumentException>(() => HandEvaluator.Evaluate(Card.ParseMany(cards)));
    }
}
