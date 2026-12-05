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
