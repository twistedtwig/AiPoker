using AiPoker.Contracts.Tables;
using AiPoker.Web.Progression;

namespace AiPoker.Web.Tests.Progression;

public class TableRequirementTextTests
{
    [Test]
    public void FindParts_GivenNull_ReturnsEmpty()
    {
        TableRequirementText.FindParts(null).ShouldBeEmpty();
    }

    [Test]
    public void FindParts_GivenNoLimits_ReturnsEmpty()
    {
        TableRequirementText.FindParts(new TableRequirementsDto(null, null, null, "Any")).ShouldBeEmpty();
    }

    [TestCase(3, 10, "Levels 3–10")]
    [TestCase(3, null, "Level 3+")]
    [TestCase(null, 5, "Up to level 5")]
    [TestCase(1, 5, "Up to level 5")]
    [TestCase(4, 4, "Level 4 only")]
    public void FindParts_GivenLevelLimits_DescribesThem(int? minimumLevel, int? maximumLevel, string expected)
    {
        TableRequirementText.FindParts(new TableRequirementsDto(minimumLevel, maximumLevel, null, "Any")).ShouldBe([expected]);
    }

    [TestCase("HumanOnly", "Humans only")]
    [TestCase("AiOnly", "AI only")]
    public void FindParts_GivenPersonaTypeLimit_DescribesIt(string allowedPersonaTypes, string expected)
    {
        TableRequirementText.FindParts(new TableRequirementsDto(null, null, null, allowedPersonaTypes)).ShouldBe([expected]);
    }

    [Test]
    public void FindParts_GivenEveryLimit_ReturnsAllPartsInOrder()
    {
        var parts = TableRequirementText.FindParts(new TableRequirementsDto(3, 10, 1500, "HumanOnly"));

        parts.ShouldBe(["Levels 3–10", "Humans only", "Needs 1,500 credits"]);
    }
}
