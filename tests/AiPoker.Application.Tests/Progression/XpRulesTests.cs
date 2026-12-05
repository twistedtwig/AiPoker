using AiPoker.Application.Progression;

namespace AiPoker.Application.Tests.Progression;

public class XpRulesTests
{
    [TestCase(5, 2.0, 0.1)]
    [TestCase(5, 2.5, 1.0)]
    [TestCase(5, 1.0, 0.1)]
    [TestCase(5, 5.0, 1.0)]
    [TestCase(5, 7.9, 1.0)]
    [TestCase(5, 8.0, 1.5)]
    [TestCase(1, 4.0, 1.5)]
    [TestCase(1, 0.0, 1.0)]
    public void GetMultiplier_GivenOpponentAverageLevel_ReturnsExpectedMultiplier(int personaLevel, double opponentAverageLevel, double expected)
    {
        XpRules.GetMultiplier(personaLevel, opponentAverageLevel).ShouldBe((decimal)expected);
    }

    [TestCase(0, 1.0)]
    [TestCase(-3, 1.0)]
    [TestCase(73, 0.8)]
    [TestCase(146, 0.6)]
    [TestCase(365, 0.0)]
    [TestCase(500, 0.0)]
    public void GetDecayFactor_GivenAgeInDays_FadesInAStraightLineOverAYear(int ageInDays, double expected)
    {
        XpRules.GetDecayFactor(ageInDays).ShouldBe((decimal)expected);
    }
}

public class LevelCalculatorTests
{
    [TestCase(0, 1)]
    [TestCase(99.99, 1)]
    [TestCase(100, 2)]
    [TestCase(299, 2)]
    [TestCase(300, 3)]
    [TestCase(799, 3)]
    [TestCase(800, 4)]
    [TestCase(1299, 4)]
    [TestCase(1300, 5)]
    [TestCase(5800, 14)]
    public void GetLevel_GivenXp_ReturnsLevel(double xp, int expectedLevel)
    {
        LevelCalculator.GetLevel((decimal)xp).ShouldBe(expectedLevel);
    }

    [TestCase(1, 0)]
    [TestCase(2, 100)]
    [TestCase(3, 300)]
    [TestCase(4, 800)]
    [TestCase(5, 1300)]
    [TestCase(6, 1800)]
    public void GetXpRequiredForLevel_GivenLevel_ReturnsCumulativeXp(int level, int expectedXp)
    {
        LevelCalculator.GetXpRequiredForLevel(level).ShouldBe(expectedXp);
    }

    [Test]
    public void GetProgress_GivenXpPartWayThroughALevel_ReturnsXpIntoLevelAndPercentage()
    {
        var progress = LevelCalculator.GetProgress(550);

        progress.Level.ShouldBe(3);
        progress.XpIntoLevel.ShouldBe(250);
        progress.XpForNextLevel.ShouldBe(500);
        progress.PercentToNextLevel.ShouldBe(50m);
    }
}
