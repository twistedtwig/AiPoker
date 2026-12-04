using AiPoker.Web.Authentication;

namespace AiPoker.Web.Tests.Authentication;

public class ReturnUrlsTests
{
    [TestCase(null, "/")]
    [TestCase("", "/")]
    [TestCase("/tables", "/tables")]
    [TestCase("tables/8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001", "/tables/8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001")]
    [TestCase("https://evil.example/phish", "/")]
    [TestCase("//evil.example", "/")]
    [TestCase("/\\evil.example", "/")]
    public void MakeLocal_GivenReturnUrl_OnlyAllowsLocalPaths(string? returnUrl, string expected)
    {
        ReturnUrls.MakeLocal(returnUrl).ShouldBe(expected);
    }

    [Test]
    public void BuildLoginUrl_GivenPath_EscapesReturnUrl()
    {
        AuthenticationEndpoints.BuildLoginUrl("/tables?gameTypeId=1").ShouldBe("/authentication/login?returnUrl=%2Ftables%3FgameTypeId%3D1");
    }
}
