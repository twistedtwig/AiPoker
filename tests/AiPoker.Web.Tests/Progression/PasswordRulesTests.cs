using System.ComponentModel.DataAnnotations;
using AiPoker.Contracts.Accounts;
using AiPoker.Web.Progression;

namespace AiPoker.Web.Tests.Progression;

public class PasswordRulesTests
{
    [TestCase("Abcdefg1")]
    [TestCase("Sup3r-secret!")]
    [TestCase("ÄbcdefG9 with spaces")]
    public void FindProblems_GivenValidPassword_ReturnsNoProblems(string password)
    {
        PasswordRules.FindProblems(password).ShouldBeEmpty();
        PasswordRules.IsValid(password).ShouldBeTrue();
    }

    [TestCase("Abcde1", "at least 8 characters")]
    [TestCase("abcdefg1", "upper case letter")]
    [TestCase("ABCDEFG1", "lower case letter")]
    [TestCase("Abcdefgh", "digit")]
    [TestCase("Éclair12", "upper case letter")]
    [TestCase("ÉCLAIRé1", "lower case letter")]
    public void FindProblems_GivenPasswordBreakingOneRule_ReturnsThatProblem(string password, string expected)
    {
        PasswordRules.FindProblems(password).ShouldHaveSingleItem().ShouldContain(expected);
    }

    [Test]
    public void FindProblems_GivenNull_ReturnsEveryProblem()
    {
        PasswordRules.FindProblems(null).Count.ShouldBe(4);
    }

    [TestCase("", true)]
    [TestCase("Abcdefg1", true)]
    [TestCase("short", false)]
    public void PasswordRulesAttribute_GivenValue_ValidatesAgainstRules(string password, bool expected)
    {
        var model = new PasswordModel { Password = password };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        isValid.ShouldBe(expected);
        if (!expected)
        {
            results.ShouldHaveSingleItem().MemberNames.ShouldBe([nameof(PasswordModel.Password)]);
        }
    }

    private sealed class PasswordModel
    {
        [PasswordRules]
        public string Password { get; set; } = string.Empty;
    }
}
