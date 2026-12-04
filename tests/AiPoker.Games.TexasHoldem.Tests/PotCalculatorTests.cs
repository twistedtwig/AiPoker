namespace AiPoker.Games.TexasHoldem.Tests;

public class PotCalculatorTests
{
    [Test]
    public void Calculate_GivenEqualContributions_ReturnsSingleMainPot()
    {
        var pots = PotCalculator.Calculate([new(1, 10, false), new(2, 10, false), new(3, 10, false)]);

        pots.Count.ShouldBe(1);
        pots[0].Amount.ShouldBe(30);
        pots[0].EligibleSeatNumbers.ShouldBe([1, 2, 3]);
    }

    [Test]
    public void Calculate_GivenTwoAllInsOfDifferentSizes_ReturnsMainAndTwoSidePots()
    {
        var pots = PotCalculator.Calculate([new(1, 5, false), new(2, 20, false), new(3, 50, false), new(4, 50, false)]);

        pots.Select(pot => pot.Amount).ShouldBe([20L, 45L, 60L]);
        pots[0].EligibleSeatNumbers.ShouldBe([1, 2, 3, 4]);
        pots[1].EligibleSeatNumbers.ShouldBe([2, 3, 4]);
        pots[2].EligibleSeatNumbers.ShouldBe([3, 4]);
    }

    [Test]
    public void Calculate_GivenFoldedContributions_AddsChipsButNotEligibility()
    {
        var pots = PotCalculator.Calculate([new(1, 8, true), new(2, 4, false), new(3, 10, false)]);

        pots.Sum(pot => pot.Amount).ShouldBe(22);
        pots[0].Amount.ShouldBe(12);
        pots[0].EligibleSeatNumbers.ShouldBe([2, 3]);
        pots[1].Amount.ShouldBe(10);
        pots[1].EligibleSeatNumbers.ShouldBe([3]);
    }
}
