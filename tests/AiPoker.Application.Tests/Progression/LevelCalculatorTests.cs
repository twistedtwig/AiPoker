using AiPoker.Application.Progression;

namespace AiPoker.Application.Tests.Progression;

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
