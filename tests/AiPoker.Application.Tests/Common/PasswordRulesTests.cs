using AiPoker.Application.Common;

namespace AiPoker.Application.Tests.Common;

public class PasswordRulesTests
{
    [TestCase("Abcdefg1", true)]
    [TestCase("Sup3r-secret!", true)]
    [TestCase("abcdefg1", false)]
    [TestCase("ABCDEFG1", false)]
    [TestCase("Abcdefgh", false)]
    [TestCase("Abcde1", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsStrong_GivenPassword_ChecksLengthUpperLowerAndDigit(string? password, bool expected)
    {
        PasswordRules.IsStrong(password).ShouldBe(expected);
    }
}
