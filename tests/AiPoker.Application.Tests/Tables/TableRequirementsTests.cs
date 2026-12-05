using AiPoker.Application.Tables;
using AiPoker.Domain;

namespace AiPoker.Application.Tests.Tables;

public class TableRequirementsTests
{
    [TestCase(AllowedPersonaTypes.Any, PersonaType.Ai, null)]
    [TestCase(AllowedPersonaTypes.HumanOnly, PersonaType.Human, null)]
    [TestCase(AllowedPersonaTypes.HumanOnly, PersonaType.Ai, "This table is for human players only.")]
    [TestCase(AllowedPersonaTypes.AiOnly, PersonaType.Human, "This table is for AI players only.")]
    [TestCase(AllowedPersonaTypes.AiOnly, PersonaType.Ai, null)]
    public void FindReasonCannotSit_GivenPersonaType_ChecksAllowedTypes(AllowedPersonaTypes allowed, PersonaType personaType, string? expected)
    {
        var table = new Table { AllowedPersonaTypes = allowed };

        TableRequirements.FindReasonCannotSit(table, new Persona { Type = personaType }, 0).ShouldBe(expected);
    }

    [TestCase(2, "You need to be level 3 or higher to sit here.")]
    [TestCase(3, null)]
    [TestCase(4, null)]
    public void FindReasonCannotSit_GivenMinimumLevelOfThree_ChecksLevel(int level, string? expected)
    {
        var table = new Table { MinimumLevel = 3 };

        TableRequirements.FindReasonCannotSit(table, new Persona { Level = level }, 0).ShouldBe(expected);
    }

    [TestCase(10, 10, null)]
    [TestCase(11, 10, "This table is for players up to level 10.")]
    public void FindReasonCannotSit_GivenMaximumLevel_ChecksLevel(int level, int maximumLevel, string? expected)
    {
        var table = new Table { MaximumLevel = maximumLevel };

        TableRequirements.FindReasonCannotSit(table, new Persona { Level = level }, 0).ShouldBe(expected);
    }

    [TestCase(499, "You need at least 500 credits in your account to sit here.")]
    [TestCase(500, null)]
    public void FindReasonCannotSit_GivenMinimumAccountCredits_ChecksCredits(long credits, string? expected)
    {
        var table = new Table { MinimumAccountCredits = 500 };

        TableRequirements.FindReasonCannotSit(table, new Persona(), credits).ShouldBe(expected);
    }
}
